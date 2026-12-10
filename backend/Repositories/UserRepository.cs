using CodeTestPro.Api.Data;
using CodeTestPro.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<bool> AnyAdminExistsAsync();
    Task<List<StudentSummaryDto>> GetAllStudentsWithStatsAsync();
    Task AddAsync(User user);
    Task SaveChangesAsync();
}

public record StudentSummaryDto(
    int Id,
    string Email,
    string? Name,
    string? Dept,
    string? College,
    string? Year,
    string? Batch,
    bool IsProfileComplete,
    DateTime CreatedAt,
    int SubmissionsCount
);

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<User?> GetByIdAsync(int id) => _db.Users.FindAsync(id).AsTask();

    public Task<User?> GetByEmailAsync(string email) =>
        _db.Users.FirstOrDefaultAsync(u => u.Email == email);

    public Task<bool> AnyAdminExistsAsync() =>
        _db.Users.AnyAsync(u => u.Role == "Admin");

    public Task<List<StudentSummaryDto>> GetAllStudentsWithStatsAsync() =>
        _db.Users
            .Where(u => u.Role == "Student")
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new StudentSummaryDto(
                u.Id,
                u.Email,
                u.Name,
                u.Dept,
                u.College,
                u.Year,
                u.Batch,
                u.IsProfileComplete,
                u.CreatedAt,
                u.Submissions.Count))
            .ToListAsync();

    public async Task AddAsync(User user) => await _db.Users.AddAsync(user);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
