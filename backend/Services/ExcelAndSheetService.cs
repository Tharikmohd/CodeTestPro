using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using CodeTestPro.Api.Models;

namespace CodeTestPro.Api.Services;

public class ExcelAndSheetService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ExcelAndSheetService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public List<McqQuestion> ParseMcqsFromExcel(Stream stream, int topicId)
    {
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("Excel file contains no worksheets.");

        var rows = worksheet.RowsUsed().ToList();
        if (rows.Count < 2)
            throw new InvalidOperationException("Excel file must contain a header row and at least one question row.");

        var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var headerRow = rows[0];
        foreach (var cell in headerRow.CellsUsed())
        {
            var header = cell.GetString().Trim();
            if (!string.IsNullOrEmpty(header))
                headerMap[header] = cell.Address.ColumnNumber;
        }

        int Col(string[] aliases, int fallback)
        {
            foreach (var alias in aliases)
            {
                if (headerMap.TryGetValue(alias, out var idx))
                    return idx;
            }
            return fallback;
        }

        var qCol = Col(new[] { "Question", "QuestionText", "Question Text" }, 1);
        var aCol = Col(new[] { "OptionA", "Option A", "A" }, 2);
        var bCol = Col(new[] { "OptionB", "Option B", "B" }, 3);
        var cCol = Col(new[] { "OptionC", "Option C", "C" }, 4);
        var dCol = Col(new[] { "OptionD", "Option D", "D" }, 5);
        var ansCol = Col(new[] { "CorrectOption", "Correct Option", "Answer", "Correct" }, 6);
        var marksCol = Col(new[] { "Marks", "Score", "Points" }, 7);

        var result = new List<McqQuestion>();
        for (int i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            var qText = row.Cell(qCol).GetString().Trim();
            if (string.IsNullOrWhiteSpace(qText)) continue;

            var optA = row.Cell(aCol).GetString().Trim();
            var optB = row.Cell(bCol).GetString().Trim();
            var optC = row.Cell(cCol).GetString().Trim();
            var optD = row.Cell(dCol).GetString().Trim();
            var correct = NormalizeCorrectOption(row.Cell(ansCol).GetString().Trim());
            var marksStr = row.Cell(marksCol).GetString().Trim();
            var marks = int.TryParse(marksStr, out var m) && m > 0 ? m : 1;

            result.Add(new McqQuestion
            {
                TopicId = topicId,
                QuestionText = qText,
                OptionA = optA,
                OptionB = optB,
                OptionC = optC,
                OptionD = optD,
                CorrectOption = correct,
                Marks = marks
            });
        }

        return result;
    }

    public async Task<List<McqQuestion>> ParseMcqsFromGoogleSheetAsync(string sheetUrl, int topicId)
    {
        var csvUrl = ConvertGoogleSheetUrlToCsv(sheetUrl);
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);

        var response = await client.GetAsync(csvUrl);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Failed to fetch Google Sheet (HTTP {(int)response.StatusCode}). Ensure the sheet is shared as 'Anyone with the link can view'.");
        }

        var csvContent = await response.Content.ReadAsStringAsync();
        if (csvContent.TrimStart().StartsWith("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ||
            csvContent.TrimStart().StartsWith("<html", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Google Sheet returned an HTML page instead of CSV. Make sure the sheet is publicly viewable ('Anyone with the link').");
        }

        return ParseMcqsFromCsv(csvContent, topicId);
    }

    public List<McqQuestion> ParseMcqsFromCsv(string csvContent, int topicId)
    {
        var records = ParseCsvRows(csvContent);
        if (records.Count < 2)
            throw new InvalidOperationException("Sheet must contain a header row and at least one question row.");

        var headers = records[0];
        var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < headers.Count; i++)
        {
            var h = headers[i].Trim();
            if (!string.IsNullOrEmpty(h) && !headerMap.ContainsKey(h))
                headerMap[h] = i;
        }

        int Col(string[] aliases, int fallback)
        {
            foreach (var alias in aliases)
            {
                if (headerMap.TryGetValue(alias, out var idx))
                    return idx;
            }
            return fallback;
        }

        var qCol = Col(new[] { "Question", "QuestionText", "Question Text" }, 0);
        var aCol = Col(new[] { "OptionA", "Option A", "A" }, 1);
        var bCol = Col(new[] { "OptionB", "Option B", "B" }, 2);
        var cCol = Col(new[] { "OptionC", "Option C", "C" }, 3);
        var dCol = Col(new[] { "OptionD", "Option D", "D" }, 4);
        var ansCol = Col(new[] { "CorrectOption", "Correct Option", "Answer", "Correct" }, 5);
        var marksCol = Col(new[] { "Marks", "Score", "Points" }, 6);

        var result = new List<McqQuestion>();
        for (int i = 1; i < records.Count; i++)
        {
            var row = records[i];
            string Get(int idx) => idx >= 0 && idx < row.Count ? row[idx].Trim() : string.Empty;

            var qText = Get(qCol);
            if (string.IsNullOrWhiteSpace(qText)) continue;

            var marks = int.TryParse(Get(marksCol), out var m) && m > 0 ? m : 1;
            result.Add(new McqQuestion
            {
                TopicId = topicId,
                QuestionText = qText,
                OptionA = Get(aCol),
                OptionB = Get(bCol),
                OptionC = Get(cCol),
                OptionD = Get(dCol),
                CorrectOption = NormalizeCorrectOption(Get(ansCol)),
                Marks = marks
            });
        }

        return result;
    }

    public byte[] GenerateSampleMcqTemplate()
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("MCQ_Template");

        var headers = new[] { "Question", "OptionA", "OptionB", "OptionC", "OptionD", "CorrectOption", "Marks" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
            cell.Style.Font.FontColor = XLColor.White;
        }

        ws.Cell(2, 1).Value = "What is the output of len('CodeTest')?";
        ws.Cell(2, 2).Value = "7";
        ws.Cell(2, 3).Value = "8";
        ws.Cell(2, 4).Value = "9";
        ws.Cell(2, 5).Value = "Error";
        ws.Cell(2, 6).Value = "B";
        ws.Cell(2, 7).Value = 2;

        ws.Cell(3, 1).Value = "Which data structure uses LIFO order?";
        ws.Cell(3, 2).Value = "Queue";
        ws.Cell(3, 3).Value = "Stack";
        ws.Cell(3, 4).Value = "Heap";
        ws.Cell(3, 5).Value = "Graph";
        ws.Cell(3, 6).Value = "B";
        ws.Cell(3, 7).Value = 2;

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExportOverallMarksToExcel(List<AssessmentSubmission> submissions)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Overall_Marks");

        var headers = new[]
        {
            "Submission ID", "Student Name", "Email", "Department", "College",
            "Year", "Batch", "Topic", "MCQ Score", "MCQ Max",
            "Coding Score", "Coding Max", "Total Score", "Max Score",
            "Percentage (%)", "Submitted At (UTC)"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (int r = 0; r < submissions.Count; r++)
        {
            var s = submissions[r];
            var row = r + 2;
            ws.Cell(row, 1).Value = s.Id;
            ws.Cell(row, 2).Value = s.User?.Name ?? "-";
            ws.Cell(row, 3).Value = s.User?.Email ?? "-";
            ws.Cell(row, 4).Value = s.User?.Dept ?? "-";
            ws.Cell(row, 5).Value = s.User?.College ?? "-";
            ws.Cell(row, 6).Value = s.User?.Year ?? "-";
            ws.Cell(row, 7).Value = s.User?.Batch ?? "-";
            ws.Cell(row, 8).Value = s.Topic?.Name ?? "-";
            ws.Cell(row, 9).Value = s.McqScore;
            ws.Cell(row, 10).Value = s.McqTotal;
            ws.Cell(row, 11).Value = s.CodingScore;
            ws.Cell(row, 12).Value = s.CodingTotal;
            ws.Cell(row, 13).Value = s.TotalScore;
            ws.Cell(row, 14).Value = s.MaxScore;
            ws.Cell(row, 15).Value = Math.Round(s.Percentage, 2);
            ws.Cell(row, 16).Value = s.SubmittedAt.ToString("yyyy-MM-dd HH:mm:ss");
        }

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static string NormalizeCorrectOption(string raw)
    {
        var val = raw.Trim().ToUpperInvariant();
        return val switch
        {
            "1" or "A" or "OPTIONA" or "OPTION A" => "A",
            "2" or "B" or "OPTIONB" or "OPTION B" => "B",
            "3" or "C" or "OPTIONC" or "OPTION C" => "C",
            "4" or "D" or "OPTIOND" or "OPTION D" => "D",
            _ => "A"
        };
    }

    private static string ConvertGoogleSheetUrlToCsv(string url)
    {
        if (url.Contains("export?format=csv", StringComparison.OrdinalIgnoreCase) ||
            url.Contains("output=csv", StringComparison.OrdinalIgnoreCase))
        {
            return url;
        }

        var match = Regex.Match(url, @"docs\.google\.com/spreadsheets/d/([a-zA-Z0-9-_]+)");
        if (!match.Success)
        {
            throw new InvalidOperationException("Invalid Google Sheets URL. Please provide a valid docs.google.com/spreadsheets URL.");
        }

        var sheetId = match.Groups[1].Value;
        var gidMatch = Regex.Match(url, @"[?&#]gid=([0-9]+)");
        var gidPart = gidMatch.Success ? $"&gid={gidMatch.Groups[1].Value}" : string.Empty;

        return $"https://docs.google.com/spreadsheets/d/{sheetId}/export?format=csv{gidPart}";
    }

    private static List<List<string>> ParseCsvRows(string csv)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < csv.Length && csv[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '\r')
                {
                    // skip
                }
                else if (c == '\n')
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                    rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else
                {
                    field.Append(c);
                }
            }
        }

        if (field.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(field.ToString());
            rows.Add(currentRow);
        }

        return rows;
    }
}
