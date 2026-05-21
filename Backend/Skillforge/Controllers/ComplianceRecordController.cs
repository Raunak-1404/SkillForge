using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skillforge.Dto.ComplianceRecordDto;
using Skillforge.Service;
using Skillforge.Utility;
using Skillforge.Domain;
using System.Security.Claims;

namespace Skillforge.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
[Authorize(Roles = nameof(UserRole.HR))]
public class ComplianceRecordController : ControllerBase
{
    private readonly IComplianceRecordService _ComplianceRecordService;
    private readonly IAuditService            _audit;
    private readonly INotificationService     _notification;

    public ComplianceRecordController(IComplianceRecordService ComplianceRecordService, IAuditService audit, INotificationService notification)
    {
        _ComplianceRecordService = ComplianceRecordService;
        _audit                   = audit;
        _notification            = notification;
    }

    private int? CallerId =>
        int.TryParse(User.FindFirstValue("id"), out int id) ? id : null;

    [HttpGet("Summary")]
    public async Task<IActionResult> GetComplianceSummary()
    {
        try
        {
            var csd = await _ComplianceRecordService.GetComplianceSummaryAsync();
            return Ok(csd);
        }
        catch (DivideByZeroException)
        {
            return BadRequest(ComplianceRecordUtility.DivideByZero);
        }
        catch (Exception)
        {
            return StatusCode(500, ComplianceRecordUtility.FetchComplianceSummaryFailed);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateComplianceRecord([FromBody] CreateComplianceRecordDto dto)
    {
        try
        {
            await _ComplianceRecordService.CreateComplianceRecordAsync(dto);
            await _audit.LogAsync(CallerId, "ComplianceRecordCreated", $"ComplianceRecord/Employee:{dto.EmployeeId}/Certification:{dto.CertificationId}");
            await _notification.NotifyComplianceRecordCreatedAsync(dto.EmployeeId, dto.CertificationId, dto.Status);
            return Ok(ComplianceRecordUtility.CreateComplianceRecordSuccess);
        }
        catch (Exception)
        {
            return StatusCode(500, ComplianceRecordUtility.CreateComplianceRecordFailed);
        }
    }

    [HttpPatch("{id}/toggle")]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var toggled = await _ComplianceRecordService.ToggleStatusAsync(id);
        if (!toggled) return NotFound("Compliance record not found.");
        await _audit.LogAsync(CallerId, "ComplianceStatusToggled", $"ComplianceRecord/{id}");
        return Ok("Status toggled successfully.");
    }

    [HttpGet("Refresh")]
    public async Task<ActionResult<string>> RefreshComplianceRecords()
    {
        try
        {
            var result = await _ComplianceRecordService.UpdateComplianceRecords();
            await _audit.LogAsync(CallerId, "ComplianceRefreshed", "ComplianceRecord/Refresh");
            return Ok(result);
        }
        catch (Exception)
        {
            return StatusCode(500, ComplianceRecordUtility.RefreshComplianceRecordsFailed);
        }
    }
}
