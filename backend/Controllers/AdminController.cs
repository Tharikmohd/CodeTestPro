using CodeTestPro.Api.DTOs;
using CodeTestPro.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CodeTestPro.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("students")]
    public async Task<IActionResult> GetAllStudents() =>
        Ok(await _adminService.GetAllStudentsAsync());

    [HttpGet("topics")]
    public async Task<IActionResult> GetTopics() =>
        Ok(await _adminService.GetTopicsAsync());

    [HttpPost("topics")]
    public async Task<IActionResult> CreateTopic([FromBody] CreateTopicRequest req)
    {
        try
        {
            return Ok(await _adminService.CreateTopicAsync(req));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("topics/{id:int}")]
    public async Task<IActionResult> DeleteTopic(int id)
    {
        var deleted = await _adminService.DeleteTopicAsync(id);
        return deleted ? Ok(new { message = "Test / Topic deleted." }) : NotFound();
    }

    [HttpPatch("topics/{id:int}/publish")]
    public async Task<IActionResult> ToggleTopicPublish(int id)
    {
        try
        {
            return Ok(await _adminService.ToggleTopicPublishAsync(id));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("questions/{topicId:int}")]
    public async Task<IActionResult> GetQuestionsByTopic(int topicId) =>
        Ok(await _adminService.GetQuestionsByTopicAsync(topicId));

    [HttpPost("mcq")]
    public async Task<IActionResult> CreateMcq([FromBody] CreateMcqRequest req)
    {
        try
        {
            return Ok(await _adminService.CreateMcqAsync(req));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("mcq/{id:int}")]
    public async Task<IActionResult> UpdateMcq(int id, [FromBody] UpdateMcqRequest req)
    {
        try
        {
            return Ok(await _adminService.UpdateMcqAsync(id, req));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("mcq/{id:int}")]
    public async Task<IActionResult> DeleteMcq(int id)
    {
        var deleted = await _adminService.DeleteMcqAsync(id);
        return deleted ? Ok(new { message = "MCQ deleted." }) : NotFound();
    }

    [HttpDelete("mcq/topic/{topicId:int}")]
    public async Task<IActionResult> DeleteAllMcqsByTopic(int topicId)
    {
        var count = await _adminService.DeleteAllMcqsByTopicAsync(topicId);
        return Ok(new { deletedCount = count, message = $"Deleted {count} MCQ questions." });
    }

    [HttpPost("mcq/import-excel")]
    public async Task<IActionResult> ImportMcqFromExcel([FromForm] int topicId, [FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Please upload a non-empty .xlsx or .csv file." });

        try
        {
            using var stream = file.OpenReadStream();
            var count = await _adminService.ImportMcqFromExcelAsync(topicId, file.FileName, stream);
            return Ok(new
            {
                importedCount = count,
                message = $"Successfully imported {count} MCQ questions."
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("mcq/import-gsheet")]
    public async Task<IActionResult> ImportMcqFromGoogleSheet([FromBody] ImportGoogleSheetRequest req)
    {
        try
        {
            var count = await _adminService.ImportMcqFromGoogleSheetAsync(req);
            return Ok(new
            {
                importedCount = count,
                message = $"Successfully imported {count} MCQ questions from Google Sheet."
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("mcq/template")]
    public IActionResult DownloadMcqTemplate()
    {
        var bytes = _adminService.GetSampleMcqTemplate();
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "mcq_import_template.xlsx");
    }

    [HttpPost("coding")]
    public async Task<IActionResult> CreateCodingQuestion([FromBody] CreateCodingQuestionRequest req)
    {
        try
        {
            return Ok(await _adminService.CreateCodingQuestionAsync(req));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("coding/{id:int}")]
    public async Task<IActionResult> UpdateCodingQuestion(int id, [FromBody] UpdateCodingQuestionRequest req)
    {
        try
        {
            return Ok(await _adminService.UpdateCodingQuestionAsync(id, req));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("coding/{id:int}")]
    public async Task<IActionResult> DeleteCodingQuestion(int id)
    {
        var deleted = await _adminService.DeleteCodingQuestionAsync(id);
        return deleted ? Ok(new { message = "Coding question deleted." }) : NotFound();
    }

    [HttpDelete("coding/topic/{topicId:int}")]
    public async Task<IActionResult> DeleteAllCodingByTopic(int topicId)
    {
        var count = await _adminService.DeleteAllCodingByTopicAsync(topicId);
        return Ok(new { deletedCount = count, message = $"Deleted {count} coding questions." });
    }

    [HttpPost("coding/{codingId:int}/testcases")]
    public async Task<IActionResult> AddTestCase(int codingId, [FromBody] TestCaseDto dto)
    {
        try
        {
            return Ok(await _adminService.AddTestCaseAsync(codingId, dto));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPatch("testcases/{testCaseId:int}/toggle-sample")]
    public async Task<IActionResult> ToggleTestCaseSample(int testCaseId)
    {
        try
        {
            return Ok(await _adminService.ToggleTestCaseSampleAsync(testCaseId));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("testcases/{testCaseId:int}")]
    public async Task<IActionResult> DeleteTestCase(int testCaseId)
    {
        var deleted = await _adminService.DeleteTestCaseAsync(testCaseId);
        return deleted ? Ok(new { message = "Test case deleted." }) : NotFound();
    }

    [HttpGet("smtp")]
    public async Task<IActionResult> GetSmtpSettings() =>
        Ok(await _adminService.GetSmtpSettingsAsync());

    [HttpPut("smtp")]
    public async Task<IActionResult> SaveSmtpSettings([FromBody] UpdateSmtpRequest req) =>
        Ok(await _adminService.SaveSmtpSettingsAsync(req));

    [HttpPost("smtp/test")]
    public async Task<IActionResult> TestSmtp([FromBody] TestSmtpRequest req)
    {
        try
        {
            await _adminService.SendTestSmtpAsync(req.ToEmail);
            return Ok(new { message = $"Test email sent successfully to {req.ToEmail}." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"SMTP test failed: {ex.Message}" });
        }
    }

    [HttpGet("marks")]
    public async Task<IActionResult> GetOverallMarks() =>
        Ok(await _adminService.GetOverallMarksAsync());

    [HttpGet("marks/export")]
    public async Task<IActionResult> ExportOverallMarksExcel()
    {
        var bytes = await _adminService.ExportOverallMarksExcelAsync();
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"CodeTestPro_Overall_Marks_{DateTime.UtcNow:yyyyMMdd_HHmm}.xlsx");
    }
}
