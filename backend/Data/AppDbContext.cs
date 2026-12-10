using CodeTestPro.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<OtpRecord> OtpRecords => Set<OtpRecord>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<McqQuestion> McqQuestions => Set<McqQuestion>();
    public DbSet<CodingQuestion> CodingQuestions => Set<CodingQuestion>();
    public DbSet<CodingTestCase> CodingTestCases => Set<CodingTestCase>();
    public DbSet<AssessmentSubmission> AssessmentSubmissions => Set<AssessmentSubmission>();
    public DbSet<SmtpSetting> SmtpSettings => Set<SmtpSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .HasMaxLength(255);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Topic>()
            .Property(t => t.Slug)
            .HasMaxLength(100);

        modelBuilder.Entity<Topic>()
            .HasIndex(t => t.Slug)
            .IsUnique();

        modelBuilder.Entity<McqQuestion>()
            .HasOne(q => q.Topic)
            .WithMany(t => t.McqQuestions)
            .HasForeignKey(q => q.TopicId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CodingQuestion>()
            .HasOne(q => q.Topic)
            .WithMany(t => t.CodingQuestions)
            .HasForeignKey(q => q.TopicId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CodingTestCase>()
            .HasOne(tc => tc.CodingQuestion)
            .WithMany(q => q.TestCases)
            .HasForeignKey(tc => tc.CodingQuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AssessmentSubmission>()
            .HasOne(s => s.User)
            .WithMany(u => u.Submissions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AssessmentSubmission>()
            .HasOne(s => s.Topic)
            .WithMany()
            .HasForeignKey(s => s.TopicId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
