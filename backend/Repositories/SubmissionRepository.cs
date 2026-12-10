using CodeTestPro.Api.Data;
using CodeTestPro.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Repositories;

public interface ISubmissionRepository
{
    Task AddAsync(AssessmentSubmission submission);
    Task<List<AssessmentSubmission>> GetByStudentIdAsync(int userId);
    Task<AssessmentSubmission?> GetByIdForStudentAsync(int id, int userId);
    Task<List<AssessmentSubmission>> GetAllWithDetailsAsync();
    Task SaveChangesAsync();
}

public class SubmissionRepository : ISubmissionRepository
{
    private readonly AppDbContext _db;

    public SubmissionRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(AssessmentSubmission submission) =>
        await _db.AssessmentSubmissions.AddAsync(submission);

    public Task<List<AssessmentSubmission>> GetByStudentIdAsync(int userId) =>
        _db.AssessmentSubmissions
            .Include(s => s.Topic)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync();

    public Task<AssessmentSubmission?> GetByIdForStudentAsync(int id, int userId) =>
        _db.AssessmentSubmissions
            .Include(x => x.Topic)
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

    public Task<List<AssessmentSubmission>> GetAllWithDetailsAsync() =>
        _db.AssessmentSubmissions
            .Include(s => s.User)
            .Include(s => s.Topic)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync();

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
