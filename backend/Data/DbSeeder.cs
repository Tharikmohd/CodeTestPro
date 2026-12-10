using CodeTestPro.Api.Models;
using CodeTestPro.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CodeTestPro.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Topics ADD COLUMN IsPublished TINYINT(1) NOT NULL DEFAULT 1;");
        }
        catch
        {
            // Column already exists
        }

        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Users ADD COLUMN IsEmailVerified TINYINT(1) NOT NULL DEFAULT 1;");
        }
        catch { }

        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Users ADD COLUMN EmailVerificationToken VARCHAR(255) NULL;");
        }
        catch { }

        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Users ADD COLUMN EmailVerificationExpiresAt DATETIME(6) NULL;");
        }
        catch { }

        try
        {
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS SmtpSettings (
                    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
                    Host VARCHAR(255) NOT NULL,
                    Port INT NOT NULL DEFAULT 587,
                    Username VARCHAR(255) NOT NULL,
                    Password VARCHAR(255) NOT NULL,
                    FromEmail VARCHAR(255) NOT NULL,
                    EnableSsl TINYINT(1) NOT NULL DEFAULT 1,
                    UpdatedAt DATETIME(6) NOT NULL
                );");
        }
        catch
        {
            // Table already exists
        }

        if (!await db.Users.AnyAsync(u => u.Role == "Admin"))
        {
            db.Users.Add(new User
            {
                Email = "admin@codetestpro.com",
                Role = "Admin",
                Name = "System Administrator",
                PasswordHash = PasswordHelper.HashPassword("Admin@123"),
                IsProfileComplete = true
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Topics.AnyAsync())
        {
            var python = new Topic
            {
                Name = "Python",
                Slug = "python",
                LanguageKey = "python",
                Description = "Core Python syntax, data structures, algorithms, and problem solving.",
                DurationMinutes = 45
            };
            var cpp = new Topic
            {
                Name = "C++",
                Slug = "cpp",
                LanguageKey = "cpp",
                Description = "Modern C++, STL containers, pointers, and algorithmic coding challenges.",
                DurationMinutes = 45
            };
            var csharp = new Topic
            {
                Name = "C#",
                Slug = "csharp",
                LanguageKey = "csharp",
                Description = "C# .NET fundamentals, LINQ, OOP concepts, and coding problems.",
                DurationMinutes = 45
            };

            db.Topics.AddRange(python, cpp, csharp);
            await db.SaveChangesAsync();

            // Seed MCQs
            db.McqQuestions.AddRange(
                // Python MCQs
                new McqQuestion
                {
                    TopicId = python.Id,
                    QuestionText = "What is the output of print(type([]) is list) in Python?",
                    OptionA = "False",
                    OptionB = "True",
                    OptionC = "<class 'list'>",
                    OptionD = "TypeError",
                    CorrectOption = "B",
                    Marks = 2
                },
                new McqQuestion
                {
                    TopicId = python.Id,
                    QuestionText = "Which keyword is used to define an anonymous function in Python?",
                    OptionA = "def",
                    OptionB = "func",
                    OptionC = "lambda",
                    OptionD = "inline",
                    CorrectOption = "C",
                    Marks = 2
                },
                new McqQuestion
                {
                    TopicId = python.Id,
                    QuestionText = "What does list slicing nums[::-1] do?",
                    OptionA = "Sorts the list in descending order",
                    OptionB = "Returns a reversed copy of the list",
                    OptionC = "Removes the last element",
                    OptionD = "Raises an IndexError",
                    CorrectOption = "B",
                    Marks = 2
                },
                // C++ MCQs
                new McqQuestion
                {
                    TopicId = cpp.Id,
                    QuestionText = "Which STL container stores elements in contiguous memory and supports O(1) random access?",
                    OptionA = "std::list",
                    OptionB = "std::set",
                    OptionC = "std::vector",
                    OptionD = "std::map",
                    CorrectOption = "C",
                    Marks = 2
                },
                new McqQuestion
                {
                    TopicId = cpp.Id,
                    QuestionText = "What is the time complexity of looking up a key in std::unordered_map on average?",
                    OptionA = "O(1)",
                    OptionB = "O(log n)",
                    OptionC = "O(n)",
                    OptionD = "O(n log n)",
                    CorrectOption = "A",
                    Marks = 2
                },
                new McqQuestion
                {
                    TopicId = cpp.Id,
                    QuestionText = "Which C++ keyword ensures a function cannot modify member variables of its class?",
                    OptionA = "static",
                    OptionB = "virtual",
                    OptionC = "const",
                    OptionD = "mutable",
                    CorrectOption = "C",
                    Marks = 2
                },
                // C# MCQs
                new McqQuestion
                {
                    TopicId = csharp.Id,
                    QuestionText = "Which LINQ method projects each element of a sequence into a new form?",
                    OptionA = "Where",
                    OptionB = "Select",
                    OptionC = "Aggregate",
                    OptionD = "GroupBy",
                    CorrectOption = "B",
                    Marks = 2
                },
                new McqQuestion
                {
                    TopicId = csharp.Id,
                    QuestionText = "In C#, which keyword is used to prevent a class from being inherited?",
                    OptionA = "static",
                    OptionB = "private",
                    OptionC = "sealed",
                    OptionD = "readonly",
                    CorrectOption = "C",
                    Marks = 2
                },
                new McqQuestion
                {
                    TopicId = csharp.Id,
                    QuestionText = "What is the default value of a bool variable in C#?",
                    OptionA = "true",
                    OptionB = "false",
                    OptionC = "null",
                    OptionD = "0",
                    CorrectOption = "B",
                    Marks = 2
                }
            );

            // Seed Coding Questions
            var pyCoding = new CodingQuestion
            {
                TopicId = python.Id,
                Title = "Sum of Even Numbers",
                Description = "Read a line of space-separated integers from standard input and print the sum of all even numbers.",
                StarterCode = "nums = list(map(int, input().split()))\n# Write your logic here and print the sum of even numbers\n",
                Marks = 10,
                TestCases = new List<CodingTestCase>
                {
                    new() { Input = "1 2 3 4 5 6", ExpectedOutput = "12", IsSample = true },
                    new() { Input = "10 15 20", ExpectedOutput = "30", IsSample = false },
                    new() { Input = "1 3 5 7", ExpectedOutput = "0", IsSample = false }
                }
            };

            var cppCoding = new CodingQuestion
            {
                TopicId = cpp.Id,
                Title = "Maximum Element in Array",
                Description = "Read N followed by N integers from standard input, and print the maximum integer.",
                StarterCode = "#include <iostream>\nusing namespace std;\n\nint main() {\n    int n;\n    cin >> n;\n    // Read n integers and print the maximum\n    return 0;\n}",
                Marks = 10,
                TestCases = new List<CodingTestCase>
                {
                    new() { Input = "5\n1 9 3 7 2", ExpectedOutput = "9", IsSample = true },
                    new() { Input = "3\n-10 -3 -50", ExpectedOutput = "-3", IsSample = false },
                    new() { Input = "1\n42", ExpectedOutput = "42", IsSample = false }
                }
            };

            var csCoding = new CodingQuestion
            {
                TopicId = csharp.Id,
                Title = "Reverse a String",
                Description = "Read a single line string from standard input and print the reversed string.",
                StarterCode = "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        string s = Console.ReadLine() ?? \"\";\n        // Reverse s and print it\n    }\n}",
                Marks = 10,
                TestCases = new List<CodingTestCase>
                {
                    new() { Input = "hello", ExpectedOutput = "olleh", IsSample = true },
                    new() { Input = "CodeTestPro", ExpectedOutput = "orPtseTedoC", IsSample = false },
                    new() { Input = "12345", ExpectedOutput = "54321", IsSample = false }
                }
            };

            db.CodingQuestions.AddRange(pyCoding, cppCoding, csCoding);
            await db.SaveChangesAsync();
        }
    }
}
