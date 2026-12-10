using CodeTestPro.Api.Data;
using CodeTestPro.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Repositories;

public interface IOtpRepository
{
    Task AddAsync(OtpRecord otp);
    Task<OtpRecord?> GetLatestValidAsync(string email);
    Task SaveChangesAsync();
}

public class OtpRepository : IOtpRepository
{
    private readonly AppDbContext _db;

    public OtpRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(OtpRecord otp) => await _db.OtpRecords.AddAsync(otp);

    public Task<OtpRecord?> GetLatestValidAsync(string email) =>
        _db.OtpRecords
            .Where(o => o.Email == email && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
