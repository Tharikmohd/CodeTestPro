using System.ComponentModel.DataAnnotations;

namespace CodeTestPro.Api.Models;

public class User
{
    public int Id { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Student"; // "Admin" or "Student"

    public string? PasswordHash { get; set; } // Used for Admin login

    // Student details
    public string? Name { get; set; }
    public string? Dept { get; set; }
    public string? College { get; set; }
    public string? Year { get; set; }
    public string? Batch { get; set; }
    public bool IsProfileComplete { get; set; }

    public bool IsEmailVerified { get; set; } = true;
    public string? EmailVerificationToken { get; set; }
    public DateTime? EmailVerificationExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AssessmentSubmission> Submissions { get; set; } = new List<AssessmentSubmission>();
}

public class OtpRecord
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Topic
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // Python, C++, C#
    public string Slug { get; set; } = string.Empty; // python, cpp, csharp
    public string LanguageKey { get; set; } = string.Empty; // python, cpp, csharp
    public string Description { get; set; } = string.Empty;
    public int DurationMinutes { get; set; } = 45;
    public bool IsPublished { get; set; } = true;

    public ICollection<McqQuestion> McqQuestions { get; set; } = new List<McqQuestion>();
    public ICollection<CodingQuestion> CodingQuestions { get; set; } = new List<CodingQuestion>();
}

public class McqQuestion
{
    public int Id { get; set; }
    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    public string QuestionText { get; set; } = string.Empty;
    public string OptionA { get; set; } = string.Empty;
    public string OptionB { get; set; } = string.Empty;
    public string OptionC { get; set; } = string.Empty;
    public string OptionD { get; set; } = string.Empty;
    public string CorrectOption { get; set; } = "A"; // A, B, C, D
    public int Marks { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CodingQuestion
{
    public int Id { get; set; }
    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StarterCode { get; set; } = string.Empty;
    public int Marks { get; set; } = 10;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CodingTestCase> TestCases { get; set; } = new List<CodingTestCase>();
}

public class CodingTestCase
{
    public int Id { get; set; }
    public int CodingQuestionId { get; set; }
    public CodingQuestion? CodingQuestion { get; set; }

    public string Input { get; set; } = string.Empty;
    public string ExpectedOutput { get; set; } = string.Empty;
    public bool IsSample { get; set; }
}

public class AssessmentSubmission
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }

    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    public double McqScore { get; set; }
    public double McqTotal { get; set; }
    public double CodingScore { get; set; }
    public double CodingTotal { get; set; }
    public double TotalScore { get; set; }
    public double MaxScore { get; set; }
    public double Percentage { get; set; }

    public string McqAnswersJson { get; set; } = "[]";
    public string CodingResultsJson { get; set; } = "[]";
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}

public class SmtpSetting
{
    public int Id { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
