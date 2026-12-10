using System.Security.Claims;
using CodeTestPro.Api.DTOs;
using CodeTestPro.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CodeTestPro.Api.Controllers;

[ApiController]
[Route("api/student")]
[Authorize(Roles = "Student")]
public class StudentController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentController(IStudentService studentService)
    {
        _studentService = studentService;
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] StudentProfileRequest req)
    {
        try
        {
            return Ok(await _studentService.UpdateProfileAsync(GetUserId(), req));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("topics")]
    public async Task<IActionResult> GetTopics() =>
        Ok(await _studentService.GetTopicsAsync());

    [HttpGet("assessment/{slug}")]
    public async Task<IActionResult> GetAssessmentByTopic(string slug)
    {
        try
        {
            return Ok(await _studentService.GetAssessmentBySlugAsync(slug));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("code/run")]
    public async Task<IActionResult> RunCustomCode([FromBody] RunCodeRequest req) =>
        Ok(await _studentService.RunCustomCodeAsync(req));

    [HttpPost("code/run-sample")]
    public async Task<IActionResult> RunSampleTests([FromBody] RunSampleTestsRequest req)
    {
        try
        {
            return Ok(await _studentService.RunSampleTestsAsync(req));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("assessment/submit")]
    public async Task<IActionResult> SubmitAssessment([FromBody] SubmitAssessmentRequest req)
    {
        try
        {
            return Ok(await _studentService.SubmitAssessmentAsync(GetUserId(), req));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("marks")]
    public async Task<IActionResult> GetMyMarks() =>
        Ok(await _studentService.GetMyMarksAsync(GetUserId()));

    [HttpGet("marks/{id:int}")]
    public async Task<IActionResult> GetSubmissionDetails(int id)
    {
        var details = await _studentService.GetSubmissionDetailsAsync(id, GetUserId());
        return details == null ? NotFound() : Ok(details);
    }
}
