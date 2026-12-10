using System.Text.Json;
using CodeTestPro.Api.DTOs;
using CodeTestPro.Api.Models;
using CodeTestPro.Api.Repositories;

namespace CodeTestPro.Api.Services;

public interface IStudentService
{
    Task<object> UpdateProfileAsync(int userId, StudentProfileRequest req);
    Task<List<TopicSummaryDto>> GetTopicsAsync();
    Task<object> GetAssessmentBySlugAsync(string slug);
    Task<CodeExecResult> RunCustomCodeAsync(RunCodeRequest req);
    Task<object> RunSampleTestsAsync(RunSampleTestsRequest req);
    Task<object> SubmitAssessmentAsync(int userId, SubmitAssessmentRequest req);
    Task<object> GetMyMarksAsync(int userId);
    Task<object?> GetSubmissionDetailsAsync(int id, int userId);
}

public class StudentService : IStudentService
{
    private readonly IUserRepository _users;
    private readonly ITopicRepository _topics;
    private readonly IQuestionRepository _questions;
    private readonly ISubmissionRepository _submissions;
    private readonly CodeExecutionService _codeExec;

    public StudentService(
        IUserRepository users,
        ITopicRepository topics,
        IQuestionRepository questions,
        ISubmissionRepository submissions,
        CodeExecutionService codeExec)
    {
        _users = users;
        _topics = topics;
        _questions = questions;
        _submissions = submissions;
        _codeExec = codeExec;
    }

    public async Task<object> UpdateProfileAsync(int userId, StudentProfileRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) ||
            string.IsNullOrWhiteSpace(req.Dept) ||
            string.IsNullOrWhiteSpace(req.College) ||
            string.IsNullOrWhiteSpace(req.Year) ||
            string.IsNullOrWhiteSpace(req.Batch))
        {
            throw new ArgumentException("All student details (Name, Dept, College, Year, Batch) are required.");
        }

        var user = await _users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("Student not found.");

        user.Name = req.Name.Trim();
        user.Dept = req.Dept.Trim();
        user.College = req.College.Trim();
        user.Year = req.Year.Trim();
        user.Batch = req.Batch.Trim();
        user.IsProfileComplete = true;

        await _users.SaveChangesAsync();
        return AuthService.MapUser(user);
    }

    public Task<List<TopicSummaryDto>> GetTopicsAsync() => _topics.GetPublishedWithCountsAsync();

    public async Task<object> GetAssessmentBySlugAsync(string slug)
    {
        var topic = await _topics.GetBySlugWithQuestionsAsync(slug.ToLowerInvariant())
            ?? throw new KeyNotFoundException("Topic not found.");

        if (!topic.IsPublished)
            throw new KeyNotFoundException("This assessment is not published yet.");

        return new
        {
            topic = new
            {
                topic.Id,
                topic.Name,
                topic.Slug,
                topic.LanguageKey,
                topic.Description,
                topic.DurationMinutes
            },
            mcqs = topic.McqQuestions.Select(m => new
            {
                m.Id,
                m.QuestionText,
                m.OptionA,
                m.OptionB,
                m.OptionC,
                m.OptionD,
                m.Marks
            }),
            codingQuestions = topic.CodingQuestions.Select(c => new
            {
                c.Id,
                c.Title,
                c.Description,
                c.StarterCode,
                c.Marks,
                SampleTestCases = c.TestCases
                    .Where(tc => tc.IsSample)
                    .Select(tc => new { tc.Id, tc.Input, tc.ExpectedOutput })
            })
        };
    }

    public Task<CodeExecResult> RunCustomCodeAsync(RunCodeRequest req) =>
        _codeExec.ExecuteAsync(req.Language, req.Code, req.Input);

    public async Task<object> RunSampleTestsAsync(RunSampleTestsRequest req)
    {
        var question = await _questions.GetCodingByIdWithTestCasesAsync(req.CodingQuestionId)
            ?? throw new KeyNotFoundException("Coding question not found.");

        var sampleCases = question.TestCases.Where(tc => tc.IsSample).ToList();
        var lang = question.Topic?.LanguageKey ?? "python";
        var results = await _codeExec.EvaluateTestCasesAsync(lang, req.Code, sampleCases);

        return new
        {
            passed = results.Count(r => r.Passed),
            total = results.Count,
            results
        };
    }

    public async Task<object> SubmitAssessmentAsync(int userId, SubmitAssessmentRequest req)
    {
        var topic = await _topics.GetByIdWithQuestionsAsync(req.TopicId)
            ?? throw new KeyNotFoundException("Topic not found.");

        var mcqMap = req.McqAnswers.ToDictionary(a => a.QuestionId, a => a.SelectedOption);
        double mcqScore = 0;
        double mcqTotal = 0;
        var mcqBreakdown = new List<object>();

        foreach (var q in topic.McqQuestions)
        {
            mcqTotal += q.Marks;
            mcqMap.TryGetValue(q.Id, out var selected);
            var normalizedSelected = (selected ?? string.Empty).Trim().ToUpperInvariant();
            var isCorrect = normalizedSelected == q.CorrectOption.Trim().ToUpperInvariant();
            var awarded = isCorrect ? q.Marks : 0;
            mcqScore += awarded;

            mcqBreakdown.Add(new
            {
                q.Id,
                q.QuestionText,
                SelectedOption = normalizedSelected,
                q.CorrectOption,
                IsCorrect = isCorrect,
                AwardedMarks = awarded,
                MaxMarks = q.Marks
            });
        }

        var codingMap = req.CodingAnswers.ToDictionary(a => a.QuestionId, a => a.Code);
        double codingScore = 0;
        double codingTotal = 0;
        var codingBreakdown = new List<object>();

        foreach (var cq in topic.CodingQuestions)
        {
            codingTotal += cq.Marks;
            codingMap.TryGetValue(cq.Id, out var code);
            code ??= string.Empty;

            var evalResults = await _codeExec.EvaluateTestCasesAsync(topic.LanguageKey, code, cq.TestCases);
            var passedCount = evalResults.Count(r => r.Passed);
            var totalCases = evalResults.Count;
            var awarded = totalCases > 0 ? Math.Round((double)passedCount / totalCases * cq.Marks, 2) : 0;
            codingScore += awarded;

            codingBreakdown.Add(new
            {
                cq.Id,
                cq.Title,
                SubmittedCode = code,
                PassedCases = passedCount,
                TotalCases = totalCases,
                AwardedMarks = awarded,
                MaxMarks = cq.Marks,
                TestResults = evalResults.Select(r => new
                {
                    r.TestCaseId,
                    r.IsSample,
                    r.Passed,
                    Input = r.IsSample ? r.Input : "[Hidden]",
                    ExpectedOutput = r.IsSample ? r.ExpectedOutput : "[Hidden]",
                    ActualOutput = r.IsSample ? r.ActualOutput : (r.Passed ? "Matched" : "Mismatch"),
                    Error = !r.Passed && string.IsNullOrWhiteSpace(r.Error) && !r.IsSample
                        ? "Output did not match expected hidden test case."
                        : r.Error
                })
            });
        }

        var totalScore = Math.Round(mcqScore + codingScore, 2);
        var maxScore = Math.Round(mcqTotal + codingTotal, 2);
        var percentage = maxScore > 0 ? Math.Round(totalScore / maxScore * 100, 2) : 0;

        var submission = new AssessmentSubmission
        {
            UserId = userId,
            TopicId = topic.Id,
            McqScore = mcqScore,
            McqTotal = mcqTotal,
            CodingScore = codingScore,
            CodingTotal = codingTotal,
            TotalScore = totalScore,
            MaxScore = maxScore,
            Percentage = percentage,
            McqAnswersJson = JsonSerializer.Serialize(mcqBreakdown),
            CodingResultsJson = JsonSerializer.Serialize(codingBreakdown),
            SubmittedAt = DateTime.UtcNow
        };

        await _submissions.AddAsync(submission);
        await _submissions.SaveChangesAsync();

        return new
        {
            submissionId = submission.Id,
            topicName = topic.Name,
            submission.McqScore,
            submission.McqTotal,
            submission.CodingScore,
            submission.CodingTotal,
            submission.TotalScore,
            submission.MaxScore,
            submission.Percentage,
            submission.SubmittedAt
        };
    }

    public async Task<object> GetMyMarksAsync(int userId)
    {
        var list = await _submissions.GetByStudentIdAsync(userId);
        return list.Select(s => new
        {
            s.Id,
            TopicName = s.Topic?.Name ?? "-",
            TopicSlug = s.Topic?.Slug ?? "",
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

    public async Task<object?> GetSubmissionDetailsAsync(int id, int userId)
    {
        var s = await _submissions.GetByIdForStudentAsync(id, userId);
        if (s == null) return null;

        return new
        {
            s.Id,
            TopicName = s.Topic?.Name,
            TopicSlug = s.Topic?.Slug,
            Student = new
            {
                s.User?.Name,
                s.User?.Email,
                s.User?.Dept,
                s.User?.College,
                s.User?.Year,
                s.User?.Batch
            },
            s.McqScore,
            s.McqTotal,
            s.CodingScore,
            s.CodingTotal,
            s.TotalScore,
            s.MaxScore,
            s.Percentage,
            s.SubmittedAt,
            McqBreakdown = JsonSerializer.Deserialize<JsonElement>(s.McqAnswersJson),
            CodingBreakdown = JsonSerializer.Deserialize<JsonElement>(s.CodingResultsJson)
        };
    }
}
