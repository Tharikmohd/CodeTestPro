using CodeTestPro.Api.Data;
using CodeTestPro.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Repositories;

public interface ITopicRepository
{
    Task<List<TopicSummaryDto>> GetAllWithCountsAsync();
    Task<List<TopicSummaryDto>> GetPublishedWithCountsAsync();
    Task<Topic?> GetByIdAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<bool> SlugExistsAsync(string slug);
    Task<bool> AnyAsync();
    Task<Topic?> GetBySlugWithQuestionsAsync(string slug);
    Task<Topic?> GetByIdWithQuestionsAsync(int id);
    Task AddAsync(Topic topic);
    void Remove(Topic topic);
    Task AddRangeAsync(IEnumerable<Topic> topics);
    Task SaveChangesAsync();
}

public record TopicSummaryDto(
    int Id,
    string Name,
    string Slug,
    string LanguageKey,
    string Description,
    int DurationMinutes,
    bool IsPublished,
    int McqCount,
    int CodingCount,
    int TotalMarks
);

public class TopicRepository : ITopicRepository
{
    private readonly AppDbContext _db;

    public TopicRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<TopicSummaryDto>> GetAllWithCountsAsync() =>
        _db.Topics
            .Select(t => new TopicSummaryDto(
                t.Id,
                t.Name,
                t.Slug,
                t.LanguageKey,
                t.Description,
                t.DurationMinutes,
                t.IsPublished,
                t.McqQuestions.Count,
                t.CodingQuestions.Count,
                t.McqQuestions.Sum(m => m.Marks) + t.CodingQuestions.Sum(c => c.Marks)))
            .ToListAsync();

    public Task<List<TopicSummaryDto>> GetPublishedWithCountsAsync() =>
        _db.Topics
            .Where(t => t.IsPublished)
            .Select(t => new TopicSummaryDto(
                t.Id,
                t.Name,
                t.Slug,
                t.LanguageKey,
                t.Description,
                t.DurationMinutes,
                t.IsPublished,
                t.McqQuestions.Count,
                t.CodingQuestions.Count,
                t.McqQuestions.Sum(m => m.Marks) + t.CodingQuestions.Sum(c => c.Marks)))
            .ToListAsync();

    public Task<Topic?> GetByIdAsync(int id) => _db.Topics.FindAsync(id).AsTask();

    public Task<bool> ExistsAsync(int id) => _db.Topics.AnyAsync(t => t.Id == id);

    public Task<bool> SlugExistsAsync(string slug) => _db.Topics.AnyAsync(t => t.Slug == slug);

    public Task<bool> AnyAsync() => _db.Topics.AnyAsync();

    public async Task AddAsync(Topic topic) => await _db.Topics.AddAsync(topic);

    public void Remove(Topic topic) => _db.Topics.Remove(topic);

    public Task<Topic?> GetBySlugWithQuestionsAsync(string slug) =>
        _db.Topics
            .Include(t => t.McqQuestions)
            .Include(t => t.CodingQuestions)
                .ThenInclude(c => c.TestCases)
            .FirstOrDefaultAsync(t => t.Slug == slug);

    public Task<Topic?> GetByIdWithQuestionsAsync(int id) =>
        _db.Topics
            .Include(t => t.McqQuestions)
            .Include(t => t.CodingQuestions)
                .ThenInclude(c => c.TestCases)
            .FirstOrDefaultAsync(t => t.Id == id);

    public async Task AddRangeAsync(IEnumerable<Topic> topics) => await _db.Topics.AddRangeAsync(topics);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
