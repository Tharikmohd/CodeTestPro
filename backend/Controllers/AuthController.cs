using System.Security.Claims;
using CodeTestPro.Api.DTOs;
using CodeTestPro.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CodeTestPro.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("admin/login")]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginRequest req)
    {
        try
        {
            return Ok(await _authService.AdminLoginAsync(req));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("admin/register")]
    public async Task<IActionResult> AdminRegister([FromBody] AdminRegisterRequest req)
    {
        try
        {
            return Ok(await _authService.AdminRegisterAsync(req));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("admin/verify-email")]
    public async Task<IActionResult> VerifyAdminEmail([FromQuery] string email, [FromQuery] string token)
    {
        try
        {
            return Ok(await _authService.VerifyAdminEmailAsync(email, token));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("student/send-otp")]
    public async Task<IActionResult> SendStudentOtp([FromBody] StudentSendOtpRequest req)
    {
        try
        {
            return Ok(await _authService.SendStudentOtpAsync(req));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("student/verify-otp")]
    public async Task<IActionResult> VerifyStudentOtp([FromBody] StudentVerifyOtpRequest req)
    {
        try
        {
            return Ok(await _authService.VerifyStudentOtpAsync(req));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var user = await _authService.GetCurrentUserAsync(userId);
        return user == null ? Unauthorized() : Ok(user);
    }
}
