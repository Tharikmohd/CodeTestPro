using System.Text.RegularExpressions;
using CodeTestPro.Api.DTOs;
using CodeTestPro.Api.Models;
using CodeTestPro.Api.Repositories;

namespace CodeTestPro.Api.Services;

public interface IAdminService
{
    Task<List<StudentSummaryDto>> GetAllStudentsAsync();
    Task<List<TopicSummaryDto>> GetTopicsAsync();
    Task<object> CreateTopicAsync(CreateTopicRequest req);
    Task<bool> DeleteTopicAsync(int id);
    Task<object> ToggleTopicPublishAsync(int topicId);
    Task<object> GetQuestionsByTopicAsync(int topicId);
    Task<McqQuestion> CreateMcqAsync(CreateMcqRequest req);
    Task<McqQuestion> UpdateMcqAsync(int id, UpdateMcqRequest req);
    Task<bool> DeleteMcqAsync(int id);
    Task<int> DeleteAllMcqsByTopicAsync(int topicId);
    Task<int> ImportMcqFromExcelAsync(int topicId, string fileName, Stream stream);
    Task<int> ImportMcqFromGoogleSheetAsync(ImportGoogleSheetRequest req);
    byte[] GetSampleMcqTemplate();
    Task<object> CreateCodingQuestionAsync(CreateCodingQuestionRequest req);
    Task<object> UpdateCodingQuestionAsync(int id, UpdateCodingQuestionRequest req);
    Task<bool> DeleteCodingQuestionAsync(int id);
    Task<int> DeleteAllCodingByTopicAsync(int topicId);
    Task<object> AddTestCaseAsync(int codingId, TestCaseDto dto);
    Task<object> ToggleTestCaseSampleAsync(int testCaseId);
    Task<bool> DeleteTestCaseAsync(int testCaseId);
    Task<object> GetSmtpSettingsAsync();
    Task<object> SaveSmtpSettingsAsync(UpdateSmtpRequest req);
    Task SendTestSmtpAsync(string toEmail);
    Task<object> GetOverallMarksAsync();
    Task<byte[]> ExportOverallMarksExcelAsync();
}

public class AdminService : IAdminService
{
    private readonly IUserRepository _users;
    private readonly ITopicRepository _topics;
    private readonly IQuestionRepository _questions;
    private readonly ISubmissionRepository _submissions;
    private readonly ISmtpRepository _smtpRepo;
    private readonly EmailOtpService _emailOtpService;
    private readonly ExcelAndSheetService _excelService;

    public AdminService(
        IUserRepository users,
        ITopicRepository topics,
        IQuestionRepository questions,
        ISubmissionRepository submissions,
        ISmtpRepository smtpRepo,
        EmailOtpService emailOtpService,
        ExcelAndSheetService excelService)
    {
        _users = users;
        _topics = topics;
        _questions = questions;
        _submissions = submissions;
        _smtpRepo = smtpRepo;
        _emailOtpService = emailOtpService;
        _excelService = excelService;
    }

    public Task<List<StudentSummaryDto>> GetAllStudentsAsync() => _users.GetAllStudentsWithStatsAsync();

    public Task<List<TopicSummaryDto>> GetTopicsAsync() => _topics.GetAllWithCountsAsync();

    public async Task<object> CreateTopicAsync(CreateTopicRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new ArgumentException("Test / Topic name is required.");

        var lang = req.LanguageKey.Trim().ToLowerInvariant();
        if (lang is not ("python" or "cpp" or "csharp"))
            throw new ArgumentException("LanguageKey must be python, cpp, or csharp.");

        var baseSlug = Regex.Replace(req.Name.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
        if (string.IsNullOrEmpty(baseSlug)) baseSlug = lang;

        var slug = baseSlug;
        int suffix = 1;
        while (await _topics.SlugExistsAsync(slug))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var topic = new Topic
        {
            Name = req.Name.Trim(),
            Slug = slug,
            LanguageKey = lang,
            Description = req.Description.Trim(),
            DurationMinutes = req.DurationMinutes > 0 ? req.DurationMinutes : 45,
            IsPublished = req.IsPublished
        };

        await _topics.AddAsync(topic);
        await _topics.SaveChangesAsync();
        return topic;
    }

    public async Task<bool> DeleteTopicAsync(int id)
    {
        var topic = await _topics.GetByIdAsync(id);
        if (topic == null) return false;
        _topics.Remove(topic);
        await _topics.SaveChangesAsync();
        return true;
    }

    public async Task<object> ToggleTopicPublishAsync(int topicId)
    {
        var topic = await _topics.GetByIdAsync(topicId)
            ?? throw new KeyNotFoundException("Topic not found.");

        topic.IsPublished = !topic.IsPublished;
        await _topics.SaveChangesAsync();

        return new
        {
            topic.Id,
            topic.Name,
            topic.IsPublished,
            message = topic.IsPublished
                ? $"{topic.Name} assessment is now Published."
                : $"{topic.Name} assessment moved to Draft (unpublished)."
        };
    }

    public async Task<object> GetQuestionsByTopicAsync(int topicId)
    {
        var mcqs = await _questions.GetMcqsByTopicAsync(topicId);
        var coding = await _questions.GetCodingByTopicWithTestCasesAsync(topicId);

        return new
        {
            mcqs,
            coding = coding.Select(c => new
            {
                c.Id,
                c.TopicId,
                c.Title,
                c.Description,
                c.StarterCode,
                c.Marks,
                c.CreatedAt,
                TestCases = c.TestCases.Select(tc => new
                {
                    tc.Id,
                    tc.Input,
                    tc.ExpectedOutput,
                    tc.IsSample
                })
            })
        };
    }

    public async Task<McqQuestion> CreateMcqAsync(CreateMcqRequest req)
    {
        if (!await _topics.ExistsAsync(req.TopicId))
            throw new ArgumentException("Invalid topic.");

        var mcq = new McqQuestion
        {
            TopicId = req.TopicId,
            QuestionText = req.QuestionText.Trim(),
            OptionA = req.OptionA.Trim(),
            OptionB = req.OptionB.Trim(),
            OptionC = req.OptionC.Trim(),
            OptionD = req.OptionD.Trim(),
            CorrectOption = req.CorrectOption.Trim().ToUpperInvariant(),
            Marks = req.Marks > 0 ? req.Marks : 1
        };

        await _questions.AddMcqAsync(mcq);
        await _questions.SaveChangesAsync();
        return mcq;
    }

    public async Task<McqQuestion> UpdateMcqAsync(int id, UpdateMcqRequest req)
    {
        var mcq = await _questions.GetMcqByIdAsync(id)
            ?? throw new KeyNotFoundException("MCQ question not found.");

        mcq.QuestionText = req.QuestionText.Trim();
        mcq.OptionA = req.OptionA.Trim();
        mcq.OptionB = req.OptionB.Trim();
        mcq.OptionC = req.OptionC.Trim();
        mcq.OptionD = req.OptionD.Trim();
        mcq.CorrectOption = req.CorrectOption.Trim().ToUpperInvariant();
        mcq.Marks = req.Marks > 0 ? req.Marks : 1;

        await _questions.SaveChangesAsync();
        return mcq;
    }

    public async Task<bool> DeleteMcqAsync(int id)
    {
        var mcq = await _questions.GetMcqByIdAsync(id);
        if (mcq == null) return false;

        _questions.RemoveMcq(mcq);
        await _questions.SaveChangesAsync();
        return true;
    }

    public async Task<int> DeleteAllMcqsByTopicAsync(int topicId)
    {
        var count = await _questions.DeleteAllMcqsByTopicAsync(topicId);
        await _questions.SaveChangesAsync();
        return count;
    }

    public async Task<int> ImportMcqFromExcelAsync(int topicId, string fileName, Stream stream)
    {
        if (!await _topics.ExistsAsync(topicId))
            throw new ArgumentException("Invalid topic.");

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        List<McqQuestion> parsed;

        if (ext == ".csv")
        {
            using var reader = new StreamReader(stream);
            var csvText = await reader.ReadToEndAsync();
            parsed = _excelService.ParseMcqsFromCsv(csvText, topicId);
        }
        else if (ext == ".xlsx" || ext == ".xlsm")
        {
            parsed = _excelService.ParseMcqsFromExcel(stream, topicId);
        }
        else
        {
            throw new ArgumentException("Unsupported file format. Please upload .xlsx or .csv.");
        }

        if (parsed.Count == 0)
            throw new ArgumentException("No valid MCQ rows found in the uploaded file.");

        await _questions.AddMcqRangeAsync(parsed);
        await _questions.SaveChangesAsync();
        return parsed.Count;
    }

    public async Task<int> ImportMcqFromGoogleSheetAsync(ImportGoogleSheetRequest req)
    {
        if (!await _topics.ExistsAsync(req.TopicId))
            throw new ArgumentException("Invalid topic.");

        var parsed = await _excelService.ParseMcqsFromGoogleSheetAsync(req.SheetUrl, req.TopicId);
        if (parsed.Count == 0)
            throw new ArgumentException("No valid MCQ rows found in the Google Sheet.");

        await _questions.AddMcqRangeAsync(parsed);
        await _questions.SaveChangesAsync();
        return parsed.Count;
    }

    public byte[] GetSampleMcqTemplate() => _excelService.GenerateSampleMcqTemplate();

    public async Task<object> CreateCodingQuestionAsync(CreateCodingQuestionRequest req)
    {
        if (!await _topics.ExistsAsync(req.TopicId))
            throw new ArgumentException("Invalid topic.");

        if (req.TestCases == null || req.TestCases.Count == 0)
            throw new ArgumentException("At least one test case is required for auto-grading.");

        var cq = new CodingQuestion
        {
            TopicId = req.TopicId,
            Title = req.Title.Trim(),
            Description = req.Description.Trim(),
            StarterCode = req.StarterCode,
            Marks = req.Marks > 0 ? req.Marks : 10,
            TestCases = req.TestCases.Select(tc => new CodingTestCase
            {
                Input = tc.Input,
                ExpectedOutput = tc.ExpectedOutput,
                IsSample = tc.IsSample
            }).ToList()
        };

        await _questions.AddCodingAsync(cq);
        await _questions.SaveChangesAsync();
        return new { cq.Id, cq.Title, cq.Marks };
    }

    public async Task<object> UpdateCodingQuestionAsync(int id, UpdateCodingQuestionRequest req)
    {
        var cq = await _questions.GetCodingByIdAsync(id)
            ?? throw new KeyNotFoundException("Coding question not found.");

        cq.Title = req.Title.Trim();
        cq.Description = req.Description.Trim();
        cq.StarterCode = req.StarterCode;
        cq.Marks = req.Marks > 0 ? req.Marks : 10;

        await _questions.SaveChangesAsync();
        return new { cq.Id, cq.Title, cq.Description, cq.StarterCode, cq.Marks };
    }

    public async Task<bool> DeleteCodingQuestionAsync(int id)
    {
        var cq = await _questions.GetCodingByIdAsync(id);
        if (cq == null) return false;

        _questions.RemoveCoding(cq);
        await _questions.SaveChangesAsync();
        return true;
    }

    public async Task<int> DeleteAllCodingByTopicAsync(int topicId)
    {
        var count = await _questions.DeleteAllCodingByTopicAsync(topicId);
        await _questions.SaveChangesAsync();
        return count;
    }

    public async Task<object> AddTestCaseAsync(int codingId, TestCaseDto dto)
    {
        var cq = await _questions.GetCodingByIdAsync(codingId)
            ?? throw new KeyNotFoundException("Coding question not found.");

        var tc = new CodingTestCase
        {
            CodingQuestionId = cq.Id,
            Input = dto.Input,
            ExpectedOutput = dto.ExpectedOutput,
            IsSample = dto.IsSample
        };
        await _questions.AddTestCaseAsync(tc);
        await _questions.SaveChangesAsync();
        return new { tc.Id, tc.Input, tc.ExpectedOutput, tc.IsSample };
    }

    public async Task<object> ToggleTestCaseSampleAsync(int testCaseId)
    {
        var tc = await _questions.GetTestCaseByIdAsync(testCaseId)
            ?? throw new KeyNotFoundException("Test case not found.");

        tc.IsSample = !tc.IsSample;
        await _questions.SaveChangesAsync();
        return new { tc.Id, tc.IsSample };
    }

    public async Task<bool> DeleteTestCaseAsync(int testCaseId)
    {
        var tc = await _questions.GetTestCaseByIdAsync(testCaseId);
        if (tc == null) return false;
        _questions.RemoveTestCase(tc);
        await _questions.SaveChangesAsync();
        return true;
    }

    public async Task<object> GetSmtpSettingsAsync()
    {
        var (host, port, user, _, from, enableSsl) = await _emailOtpService.GetEffectiveSmtpAsync();
        return new
        {
            host,
            port,
            username = user,
            fromEmail = from,
            enableSsl,
            isConfigured = !string.IsNullOrWhiteSpace(host)
        };
    }

    public async Task<object> SaveSmtpSettingsAsync(UpdateSmtpRequest req)
    {
        var existing = await _smtpRepo.GetAsync();
        var passwordToSave = string.IsNullOrWhiteSpace(req.Password) && existing != null
            ? existing.Password
            : req.Password;

        await _smtpRepo.SaveAsync(new SmtpSetting
        {
            Host = req.Host.Trim(),
            Port = req.Port > 0 ? req.Port : 587,
            Username = req.Username.Trim(),
            Password = passwordToSave,
            FromEmail = string.IsNullOrWhiteSpace(req.FromEmail) ? req.Username.Trim() : req.FromEmail.Trim(),
            EnableSsl = req.EnableSsl
        });

        return new { message = "SMTP settings saved." };
    }

    public Task SendTestSmtpAsync(string toEmail) => _emailOtpService.SendTestEmailAsync(toEmail);

    public async Task<object> GetOverallMarksAsync()
    {
        var submissions = await _submissions.GetAllWithDetailsAsync();
        return submissions.Select(s => new
        {
            s.Id,
            StudentName = s.User?.Name ?? "-",
            Email = s.User?.Email ?? "-",
            Dept = s.User?.Dept ?? "-",
            College = s.User?.College ?? "-",
            Year = s.User?.Year ?? "-",
            Batch = s.User?.Batch ?? "-",
            TopicName = s.Topic?.Name ?? "-",
            s.McqScore,
            s.McqTotal,
            s.CodingScore,
            s.CodingTotal,
            s.TotalScore,
            s.MaxScore,
            s.Percentage,
            s.SubmittedAt
        });
    }

    public async Task<byte[]> ExportOverallMarksExcelAsync()
    {
        var submissions = await _submissions.GetAllWithDetailsAsync();
        return _excelService.ExportOverallMarksToExcel(submissions);
    }
}
