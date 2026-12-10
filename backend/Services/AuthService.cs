using System.Security.Cryptography;
using CodeTestPro.Api.DTOs;
using CodeTestPro.Api.Models;
using CodeTestPro.Api.Repositories;

namespace CodeTestPro.Api.Services;

public interface IAuthService
{
    Task<object> AdminLoginAsync(AdminLoginRequest req);
    Task<object> AdminRegisterAsync(AdminRegisterRequest req);
    Task<object> VerifyAdminEmailAsync(string email, string token);
    Task<object> SendStudentOtpAsync(StudentSendOtpRequest req);
    Task<object> VerifyStudentOtpAsync(StudentVerifyOtpRequest req);
    Task<object?> GetCurrentUserAsync(int userId);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IOtpRepository _otps;
    private readonly JwtService _jwt;
    private readonly EmailOtpService _otpService;
    private readonly IConfiguration _config;

    public AuthService(
        IUserRepository users,
        IOtpRepository otps,
        JwtService jwt,
        EmailOtpService otpService,
        IConfiguration config)
    {
        _users = users;
        _otps = otps;
        _jwt = jwt;
        _otpService = otpService;
        _config = config;
    }

    public async Task<object> AdminLoginAsync(AdminLoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var admin = await _users.GetByEmailAsync(email);
        if (admin == null || admin.Role != "Admin" || !PasswordHelper.VerifyPassword(req.Password, admin.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid admin email or password.");
        }

        if (!admin.IsEmailVerified)
        {
            throw new UnauthorizedAccessException("Your admin account is not verified yet. Please click the confirmation link sent to your email.");
        }

        return new
        {
            token = _jwt.GenerateToken(admin),
            user = MapUser(admin)
        };
    }

    public async Task<object> AdminRegisterAsync(AdminRegisterRequest req)
    {
        var name = req.Name.Trim();
        var email = req.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("Valid email address is required.");
        if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            throw new ArgumentException("Password must be at least 6 characters.");

        var existing = await _users.GetByEmailAsync(email);
        if (existing != null)
        {
            throw new ArgumentException("An account with this email already exists.");
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var admin = new User
        {
            Name = name,
            Email = email,
            Role = "Admin",
            PasswordHash = PasswordHelper.HashPassword(req.Password),
            IsProfileComplete = true,
            IsEmailVerified = false,
            EmailVerificationToken = token,
            EmailVerificationExpiresAt = DateTime.UtcNow.AddHours(24)
        };

        var frontendUrl = (_config["Frontend:Url"] ?? "http://localhost:5173").TrimEnd('/');
        var verifyLink = $"{frontendUrl}/verify-admin?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

        await _otpService.SendAdminVerificationEmailAsync(email, name, verifyLink);

        await _users.AddAsync(admin);
        await _users.SaveChangesAsync();

        return new
        {
            message = $"Admin account created! A confirmation link has been sent to {email}. Please click the link to verify your account."
        };
    }

    public async Task<object> VerifyAdminEmailAsync(string email, string token)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(normalizedEmail);

        if (user == null || user.Role != "Admin")
            throw new ArgumentException("Admin account not found.");

        if (user.IsEmailVerified)
            return new { message = "Your admin account is already verified. You can sign in now." };

        if (string.IsNullOrWhiteSpace(user.EmailVerificationToken) ||
            user.EmailVerificationToken != token.Trim() ||
            user.EmailVerificationExpiresAt < DateTime.UtcNow)
        {
            throw new ArgumentException("Invalid or expired verification link.");
        }

        user.IsEmailVerified = true;
        user.EmailVerificationToken = null;
        user.EmailVerificationExpiresAt = null;
        await _users.SaveChangesAsync();

        return new { message = "Admin account verified successfully! You can now sign in and access all admin pages." };
    }

    public async Task<object> SendStudentOtpAsync(StudentSendOtpRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            throw new ArgumentException("Please enter a valid email address.");
        }

        var existing = await _users.GetByEmailAsync(email);
        if (existing?.Role == "Admin")
        {
            throw new ArgumentException("This email belongs to an Admin account. Please use Admin Login.");
        }

        var otp = _otpService.GenerateOtp();
        await _otps.AddAsync(new OtpRecord
        {
            Email = email,
            Code = otp,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            IsUsed = false
        });
        await _otps.SaveChangesAsync();

        await _otpService.SendOtpAsync(email, otp);

        return new
        {
            message = $"A 6-digit OTP has been sent to {email}. Please check your inbox."
        };
    }

    public async Task<object> VerifyStudentOtpAsync(StudentVerifyOtpRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var code = req.Otp.Trim();

        var record = await _otps.GetLatestValidAsync(email);
        if (record == null || record.Code != code)
        {
            throw new UnauthorizedAccessException("Invalid or expired OTP.");
        }

        record.IsUsed = true;

        var student = await _users.GetByEmailAsync(email);
        if (student == null)
        {
            student = new User
            {
                Email = email,
                Role = "Student",
                IsProfileComplete = false,
                IsEmailVerified = true
            };
            await _users.AddAsync(student);
        }

        await _otps.SaveChangesAsync();
        await _users.SaveChangesAsync();

        return new
        {
            token = _jwt.GenerateToken(student),
            user = MapUser(student)
        };
    }

    public async Task<object?> GetCurrentUserAsync(int userId)
    {
        var user = await _users.GetByIdAsync(userId);
        return user == null ? null : MapUser(user);
    }

    public static object MapUser(User u) => new
    {
        u.Id,
        u.Email,
        u.Role,
        u.Name,
        u.Dept,
        u.College,
        u.Year,
        u.Batch,
        u.IsProfileComplete,
        u.IsEmailVerified
    };
}
