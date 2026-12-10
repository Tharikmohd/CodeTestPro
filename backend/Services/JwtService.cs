using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CodeTestPro.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace CodeTestPro.Api.Services;

public class JwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(User user)
    {
        var key = _config["Jwt:Key"] ?? "CodeTestPro_SuperSecret_Key_For_JWT_Auth_2026_Minimum_32Chars!";
        var issuer = _config["Jwt:Issuer"] ?? "CodeTestPro";
        var audience = _config["Jwt:Audience"] ?? "CodeTestProUsers";

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("name", user.Name ?? string.Empty)
        };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
