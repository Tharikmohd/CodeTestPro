using CodeTestPro.Api.Data;
using CodeTestPro.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Repositories;

public interface IQuestionRepository
{
    Task<List<McqQuestion>> GetMcqsByTopicAsync(int topicId);
    Task<List<CodingQuestion>> GetCodingByTopicWithTestCasesAsync(int topicId);
    Task<CodingQuestion?> GetCodingByIdWithTestCasesAsync(int id);
    Task AddMcqAsync(McqQuestion mcq);
    Task AddMcqRangeAsync(IEnumerable<McqQuestion> mcqs);
    Task<McqQuestion?> GetMcqByIdAsync(int id);
    void RemoveMcq(McqQuestion mcq);
    Task<int> DeleteAllMcqsByTopicAsync(int topicId);
    Task AddCodingAsync(CodingQuestion cq);
    Task<CodingQuestion?> GetCodingByIdAsync(int id);
    void RemoveCoding(CodingQuestion cq);
    Task<int> DeleteAllCodingByTopicAsync(int topicId);
    Task<CodingTestCase?> GetTestCaseByIdAsync(int id);
    Task AddTestCaseAsync(CodingTestCase tc);
    void RemoveTestCase(CodingTestCase tc);
    Task SaveChangesAsync();
}

public class QuestionRepository : IQuestionRepository
{
    private readonly AppDbContext _db;

    public QuestionRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<McqQuestion>> GetMcqsByTopicAsync(int topicId) =>
        _db.McqQuestions
            .Where(m => m.TopicId == topicId)
            .OrderByDescending(m => m.Id)
            .ToListAsync();

    public Task<List<CodingQuestion>> GetCodingByTopicWithTestCasesAsync(int topicId) =>
        _db.CodingQuestions
            .Include(c => c.TestCases)
            .Where(c => c.TopicId == topicId)
            .OrderByDescending(c => c.Id)
            .ToListAsync();

    public Task<CodingQuestion?> GetCodingByIdWithTestCasesAsync(int id) =>
        _db.CodingQuestions
            .Include(c => c.Topic)
            .Include(c => c.TestCases)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task AddMcqAsync(McqQuestion mcq) => await _db.McqQuestions.AddAsync(mcq);

    public async Task AddMcqRangeAsync(IEnumerable<McqQuestion> mcqs) => await _db.McqQuestions.AddRangeAsync(mcqs);

    public Task<McqQuestion?> GetMcqByIdAsync(int id) => _db.McqQuestions.FindAsync(id).AsTask();

    public void RemoveMcq(McqQuestion mcq) => _db.McqQuestions.Remove(mcq);

    public async Task<int> DeleteAllMcqsByTopicAsync(int topicId)
    {
        var list = await _db.McqQuestions.Where(m => m.TopicId == topicId).ToListAsync();
        _db.McqQuestions.RemoveRange(list);
        return list.Count;
    }

    public async Task AddCodingAsync(CodingQuestion cq) => await _db.CodingQuestions.AddAsync(cq);

    public Task<CodingQuestion?> GetCodingByIdAsync(int id) => _db.CodingQuestions.FindAsync(id).AsTask();

    public void RemoveCoding(CodingQuestion cq) => _db.CodingQuestions.Remove(cq);

    public async Task<int> DeleteAllCodingByTopicAsync(int topicId)
    {
        var list = await _db.CodingQuestions.Where(c => c.TopicId == topicId).ToListAsync();
        _db.CodingQuestions.RemoveRange(list);
        return list.Count;
    }

    public Task<CodingTestCase?> GetTestCaseByIdAsync(int id) => _db.CodingTestCases.FindAsync(id).AsTask();

    public async Task AddTestCaseAsync(CodingTestCase tc) => await _db.CodingTestCases.AddAsync(tc);

    public void RemoveTestCase(CodingTestCase tc) => _db.CodingTestCases.Remove(tc);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
