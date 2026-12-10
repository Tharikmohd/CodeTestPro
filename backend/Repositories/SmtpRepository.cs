using CodeTestPro.Api.Data;
using CodeTestPro.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Repositories;

public interface ISmtpRepository
{
    Task<SmtpSetting?> GetAsync();
    Task SaveAsync(SmtpSetting setting);
}

public class SmtpRepository : ISmtpRepository
{
    private readonly AppDbContext _db;

    public SmtpRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<SmtpSetting?> GetAsync() => _db.SmtpSettings.FirstOrDefaultAsync();

    public async Task SaveAsync(SmtpSetting setting)
    {
        var existing = await _db.SmtpSettings.FirstOrDefaultAsync();
        if (existing == null)
        {
            await _db.SmtpSettings.AddAsync(setting);
        }
        else
        {
            existing.Host = setting.Host;
            existing.Port = setting.Port;
            existing.Username = setting.Username;
            existing.Password = setting.Password;
            existing.FromEmail = setting.FromEmail;
            existing.EnableSsl = setting.EnableSsl;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
    }
}
