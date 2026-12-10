using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using CodeTestPro.Api.Repositories;

namespace CodeTestPro.Api.Services;

public class EmailOtpService
{
    private readonly IConfiguration _config;
    private readonly ISmtpRepository _smtpRepo;
    private readonly ILogger<EmailOtpService> _logger;

    public EmailOtpService(
        IConfiguration config,
        ISmtpRepository smtpRepo,
        ILogger<EmailOtpService> logger)
    {
        _config = config;
        _smtpRepo = smtpRepo;
        _logger = logger;
    }

    public string GenerateOtp() =>
        RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

    public async Task<(string Host, int Port, string User, string Pass, string From, bool EnableSsl)> GetEffectiveSmtpAsync()
    {
        // Prefer .env / IConfiguration SMTP settings when configured; fall back to DB settings
        var envHost = _config["Smtp:Host"];
        if (!string.IsNullOrWhiteSpace(envHost))
        {
            var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;
            var user = _config["Smtp:User"] ?? string.Empty;
            var pass = _config["Smtp:Pass"] ?? string.Empty;
            var from = string.IsNullOrWhiteSpace(_config["Smtp:From"]) ? user : _config["Smtp:From"]!;
            var enableSsl = !bool.TryParse(_config["Smtp:EnableSsl"], out var ssl) || ssl;
            return (envHost.Trim(), port, user, pass, from, enableSsl);
        }

        var dbSetting = await _smtpRepo.GetAsync();
        if (dbSetting != null && !string.IsNullOrWhiteSpace(dbSetting.Host))
        {
            return (
                dbSetting.Host.Trim(),
                dbSetting.Port,
                dbSetting.Username,
                dbSetting.Password,
                string.IsNullOrWhiteSpace(dbSetting.FromEmail) ? dbSetting.Username : dbSetting.FromEmail,
                dbSetting.EnableSsl
            );
        }

        return (string.Empty, 587, string.Empty, string.Empty, string.Empty, true);
    }

    public async Task SendOtpAsync(string email, string otp)
    {
        var (host, port, user, pass, from, enableSsl) = await GetEffectiveSmtpAsync();
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException("Email SMTP is not configured. Please configure SMTP in .env or Admin Settings.");
        }

        try
        {
            await SendEmailInternalAsync(
                host, port, user, pass, from, enableSsl,
                email,
                "CodeTestPro - Your Login OTP",
                $"Your one-time password (OTP) for CodeTestPro is: {otp}\n\nThis code expires in 10 minutes.",
                isHtml: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send OTP email to {Email}", email);
            throw new InvalidOperationException($"Failed to send OTP email: {ex.Message}");
        }
    }

    public async Task SendAdminVerificationEmailAsync(string email, string name, string verificationLink)
    {
        var (host, port, user, pass, from, enableSsl) = await GetEffectiveSmtpAsync();
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException("Email SMTP is not configured. Cannot send verification email.");
        }

        var body = $@"
            <div style='font-family: Arial, sans-serif; max-width: 560px; margin: 0 auto; padding: 20px;'>
                <h2>Welcome to CodeTestPro, {WebUtility.HtmlEncode(name)}!</h2>
                <p>Click the button below to verify your Admin account and gain access to the Admin Dashboard:</p>
                <p style='margin: 24px 0;'>
                    <a href='{verificationLink}' style='background:#6366f1;color:#fff;padding:12px 24px;border-radius:8px;text-decoration:none;font-weight:bold;'>
                        Verify Admin Account
                    </a>
                </p>
                <p style='color:#64748b;font-size:13px;'>Or copy this link into your browser:<br/>{WebUtility.HtmlEncode(verificationLink)}</p>
                <p style='color:#64748b;font-size:12px;'>This link expires in 24 hours.</p>
            </div>";

        await SendEmailInternalAsync(
            host, port, user, pass, from, enableSsl,
            email,
            "CodeTestPro - Confirm Your Admin Account",
            body,
            isHtml: true);
    }

    public async Task SendTestEmailAsync(string toEmail)
    {
        var (host, port, user, pass, from, enableSsl) = await GetEffectiveSmtpAsync();
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException("SMTP Host is not configured.");
        }

        await SendEmailInternalAsync(
            host, port, user, pass, from, enableSsl,
            toEmail,
            "CodeTestPro - SMTP Test Email",
            "Your CodeTestPro SMTP configuration is working correctly!",
            isHtml: false);
    }

    private static async Task SendEmailInternalAsync(
        string host,
        int port,
        string user,
        string pass,
        string from,
        bool enableSsl,
        string toEmail,
        string subject,
        string body,
        bool isHtml)
    {
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(user, pass)
        };

        using var message = new MailMessage(from, toEmail)
        {
            Subject = subject,
            Body = body,
            IsBodyHtml = isHtml
        };

        await client.SendMailAsync(message);
    }
}
