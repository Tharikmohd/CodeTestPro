using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace CodeTestPro.Api.Services;

public record CodeExecResult(bool Success, string Stdout, string Stderr, string RunnerUsed);

public record TestCaseEvalResult(
    int TestCaseId,
    bool IsSample,
    bool Passed,
    string Input,
    string ExpectedOutput,
    string ActualOutput,
    string? Error
);

public class CodeExecutionService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<CodeExecutionService> _logger;
    private static readonly SemaphoreSlim CSharpRunnerLock = new(1, 1);
    private static string? _lastCSharpCodeHash;

    public CodeExecutionService(IHttpClientFactory httpClientFactory, ILogger<CodeExecutionService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<CodeExecResult> ExecuteAsync(string language, string code, string stdin)
    {
        var lang = language.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(code))
        {
            return new CodeExecResult(false, string.Empty, "No code provided.", "none");
        }

        if (lang == "python")
        {
            var localPy = await TryRunLocalPythonAsync(code, stdin);
            if (localPy != null) return localPy;
            return await RunViaWandboxAsync("cpython-3.12.16", string.Empty, code, stdin);
        }

        if (lang == "cpp" || lang == "c++")
        {
            var localCpp = await TryRunLocalCppAsync(code, stdin);
            if (localCpp != null) return localCpp;
            return await RunViaWandboxAsync("gcc-13.2.0", "std=c++20", code, stdin);
        }

        if (lang == "csharp" || lang == "c#")
        {
            var localCs = await TryRunLocalCSharpAsync(code, stdin);
            if (localCs != null) return localCs;
            return await RunViaWandboxAsync("dotnetcore-8.0.402", string.Empty, code, stdin);
        }

        return new CodeExecResult(false, string.Empty, $"Unsupported language: {language}", "none");
    }

    public async Task<List<TestCaseEvalResult>> EvaluateTestCasesAsync(
        string language,
        string code,
        IEnumerable<Models.CodingTestCase> testCases)
    {
        var results = new List<TestCaseEvalResult>();
        foreach (var tc in testCases)
        {
            var exec = await ExecuteAsync(language, code, tc.Input);
            var actual = NormalizeOutput(exec.Stdout);
            var expected = NormalizeOutput(tc.ExpectedOutput);
            var passed = exec.Success && string.Equals(actual, expected, StringComparison.Ordinal);

            results.Add(new TestCaseEvalResult(
                tc.Id,
                tc.IsSample,
                passed,
                tc.Input,
                tc.ExpectedOutput,
                exec.Stdout.TrimEnd(),
                exec.Success ? null : exec.Stderr
            ));
        }

        return results;
    }

    public static string NormalizeOutput(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return string.Join("\n",
            s.Replace("\r\n", "\n")
             .Split('\n')
             .Select(line => line.TrimEnd()))
            .Trim();
    }

    private async Task<CodeExecResult?> TryRunLocalPythonAsync(string code, string stdin)
    {
        foreach (var exe in new[] { "python", "python3" })
        {
            if (!await CommandWorksAsync(exe, "--version")) continue;

            var tempFile = Path.Combine(Path.GetTempPath(), $"ctp_{Guid.NewGuid():N}.py");
            try
            {
                await File.WriteAllTextAsync(tempFile, code);
                return await RunProcessAsync(exe, $"\"{tempFile}\"", stdin, TimeSpan.FromSeconds(5), $"local:{exe}");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }
        return null;
    }

    private async Task<CodeExecResult?> TryRunLocalCppAsync(string code, string stdin)
    {
        if (!await CommandWorksAsync("g++", "--version")) return null;

        var dir = Path.Combine(Path.GetTempPath(), $"ctp_cpp_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var src = Path.Combine(dir, "main.cpp");
        var bin = Path.Combine(dir, OperatingSystem.IsWindows() ? "main.exe" : "main");

        try
        {
            await File.WriteAllTextAsync(src, code);
            var compile = await RunProcessAsync("g++", $"-O2 \"{src}\" -o \"{bin}\"", string.Empty, TimeSpan.FromSeconds(10), "local:g++");
            if (!compile.Success) return compile;

            return await RunProcessAsync(bin, string.Empty, stdin, TimeSpan.FromSeconds(5), "local:g++");
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    private async Task<CodeExecResult?> TryRunLocalCSharpAsync(string code, string stdin)
    {
        if (!await CommandWorksAsync("dotnet", "--version")) return null;

        await CSharpRunnerLock.WaitAsync();
        try
        {
            var runnerDir = Path.Combine(Path.GetTempPath(), "codetestpro-cs-runner");
            var csprojPath = Path.Combine(runnerDir, "Runner.csproj");
            var programPath = Path.Combine(runnerDir, "Program.cs");
            var assetsPath = Path.Combine(runnerDir, "obj", "project.assets.json");
            var outDir = Path.Combine(runnerDir, "out");
            var dllPath = Path.Combine(outDir, "Runner.dll");

            if (!Directory.Exists(runnerDir))
            {
                Directory.CreateDirectory(runnerDir);
            }

            if (!File.Exists(csprojPath))
            {
                await File.WriteAllTextAsync(csprojPath,
                    "<Project Sdk=\"Microsoft.NET.Sdk\">\n" +
                    "  <PropertyGroup>\n" +
                    "    <OutputType>Exe</OutputType>\n" +
                    "    <TargetFramework>net10.0</TargetFramework>\n" +
                    "    <ImplicitUsings>enable</ImplicitUsings>\n" +
                    "    <Nullable>enable</Nullable>\n" +
                    "  </PropertyGroup>\n" +
                    "</Project>");
            }

            if (!File.Exists(assetsPath))
            {
                var restore = await RunProcessAsync(
                    "dotnet",
                    $"restore \"{csprojPath}\"",
                    string.Empty,
                    TimeSpan.FromSeconds(60),
                    "local:dotnet");
                if (!restore.Success) return restore;
            }

            var codeHash = Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(code)));

            if (_lastCSharpCodeHash != codeHash || !File.Exists(dllPath))
            {
                await File.WriteAllTextAsync(programPath, code);
                var build = await RunProcessAsync(
                    "dotnet",
                    $"build \"{csprojPath}\" --no-restore -c Release -o \"{outDir}\"",
                    string.Empty,
                    TimeSpan.FromSeconds(45),
                    "local:dotnet");

                if (!build.Success)
                {
                    _lastCSharpCodeHash = null;
                    var err = string.IsNullOrWhiteSpace(build.Stderr) ? build.Stdout : build.Stderr;
                    return new CodeExecResult(false, string.Empty, err, "local:dotnet");
                }
                _lastCSharpCodeHash = codeHash;
            }

            return await RunProcessAsync(
                "dotnet",
                $"\"{dllPath}\"",
                stdin,
                TimeSpan.FromSeconds(5),
                "local:dotnet");
        }
        finally
        {
            CSharpRunnerLock.Release();
        }
    }

    private async Task<CodeExecResult> RunViaWandboxAsync(
        string compiler,
        string options,
        string code,
        string stdin)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(25);

            var payload = new
            {
                compiler,
                code,
                options,
                stdin
            };

            var response = await client.PostAsJsonAsync("https://wandbox.org/api/compile.json", payload);
            if (!response.IsSuccessStatusCode)
            {
                return new CodeExecResult(
                    false,
                    string.Empty,
                    $"Remote code runner returned HTTP {(int)response.StatusCode}.",
                    "wandbox");
            }

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var root = doc.RootElement;

            var compilerErr = root.TryGetProperty("compiler_error", out var ce) ? ce.GetString() ?? "" : "";
            var compilerOut = root.TryGetProperty("compiler_output", out var co) ? co.GetString() ?? "" : "";
            var programOut = root.TryGetProperty("program_output", out var po) ? po.GetString() ?? "" : "";
            var programErr = root.TryGetProperty("program_error", out var pe) ? pe.GetString() ?? "" : "";
            var statusStr = root.TryGetProperty("status", out var st) ? st.GetString() ?? "1" : "1";

            if (!string.IsNullOrWhiteSpace(compilerErr) && statusStr != "0" && string.IsNullOrEmpty(programOut))
            {
                return new CodeExecResult(false, compilerOut, compilerErr, "wandbox");
            }

            var success = statusStr == "0";
            var stderr = string.Join("\n", new[] { compilerErr, programErr }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return new CodeExecResult(success, programOut, stderr, "wandbox");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Wandbox execution failed for {Compiler}", compiler);
            return new CodeExecResult(
                false,
                string.Empty,
                $"Code execution unavailable locally and remote runner failed: {ex.Message}",
                "wandbox");
        }
    }

    private static async Task<bool> CommandWorksAsync(string exe, string args)
    {
        try
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc == null) return false;
            await proc.WaitForExitAsync(new CancellationTokenSource(3000).Token);
            return proc.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<CodeExecResult> RunProcessAsync(
        string exe,
        string args,
        string stdin,
        TimeSpan timeout,
        string runnerName)
    {
        var psi = new ProcessStartInfo(exe, args)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi);
        if (proc == null)
        {
            return new CodeExecResult(false, string.Empty, $"Failed to start {exe}", runnerName);
        }

        await proc.StandardInput.WriteAsync(stdin);
        proc.StandardInput.Close();

        using var cts = new CancellationTokenSource(timeout);
        var stdoutTask = proc.StandardOutput.ReadToEndAsync(cts.Token);
        var stderrTask = proc.StandardError.ReadToEndAsync(cts.Token);

        try
        {
            await proc.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { }
            return new CodeExecResult(false, string.Empty, "Time Limit Exceeded", runnerName);
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        return new CodeExecResult(proc.ExitCode == 0, stdout, stderr, runnerName);
    }
}
