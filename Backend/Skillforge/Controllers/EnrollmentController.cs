using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Skillforge.Domain;
using Skillforge.Dto;
using Skillforge.Service;
using System.Security.Claims;

namespace Skillforge.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
public class EnrollmentController : ControllerBase
{
    private readonly IEnrollmentService       enrollmentService;
    private readonly IModuleProgressService   _moduleProgressService;
    private readonly IAuditService            _audit;

    public EnrollmentController(IEnrollmentService _enrollmentService, IModuleProgressService moduleProgressService, IAuditService audit)
    {
        enrollmentService      = _enrollmentService;
        _moduleProgressService = moduleProgressService;
        _audit                 = audit;
    }

    private int? CallerId =>
        int.TryParse(User.FindFirstValue("id"), out int id) ? id : null;

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Employee))]
    public async Task<IActionResult> Enroll(EnrollmentDto dto)
    {
        try
        {
            var id = await enrollmentService.EnrollAsync(dto.CourseId, dto.EmployeeId);
            await _audit.LogAsync(dto.EmployeeId, "Enrolled", $"Enrollment/Course:{dto.CourseId}");
            return Created("", new { enrollmentId = id });
        }
        catch (KeyNotFoundException ex)  { return NotFound(ex.Message); }
        catch (BadHttpRequestException ex) { return BadRequest(ex.Message); }
        catch (InvalidOperationException ex) { return Conflict(ex.Message); }
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetEnrollments()
    {
        try
        {
            var userIdClaim = User.FindFirstValue("id");
            var roleClaim   = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role");
            int.TryParse(userIdClaim, out int userId);

            List<EnrollmentResponseDto> result;
            if (roleClaim == nameof(UserRole.Employee))
                result = await enrollmentService.GetEnrollmentsByEmployeeAsync(userId);
            else if (roleClaim == nameof(UserRole.Trainer))
                result = await enrollmentService.GetEnrollmentsByTrainerAsync(userId);
            else
                result = await enrollmentService.GetAllEnrollmentsAsync();

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("{enrollmentId}/modules/{moduleId}/complete")]
    [Authorize(Roles = nameof(UserRole.Employee))]
    public async Task<IActionResult> MarkModuleComplete(int enrollmentId, int moduleId)
    {
        var userIdClaim = User.FindFirstValue("id");
        if (!int.TryParse(userIdClaim, out int employeeId))
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            var (success, message, courseCompleted) =
                await _moduleProgressService.MarkModuleCompleteAsync(enrollmentId, moduleId, employeeId);

            if (!success) return BadRequest(new { message });
            return Ok(new { message, courseCompleted });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("{enrollmentId}/modules/progress")]
    [Authorize(Roles = nameof(UserRole.Employee))]
    public async Task<IActionResult> GetModuleProgress(int enrollmentId)
    {
        var userIdClaim = User.FindFirstValue("id");
        if (!int.TryParse(userIdClaim, out int employeeId))
            return Unauthorized(new { message = "Invalid token." });

        var completedIds = await _moduleProgressService.GetProgressAsync(enrollmentId, employeeId);
        return Ok(new { completedModuleIds = completedIds });
    }

    [HttpPatch("{enrollmentId}/status")]
    [Authorize(Roles = nameof(UserRole.Trainer))]
    public async Task<IActionResult> UpdateEnrollmentStatus(int enrollmentId, [FromBody] UpdateStatusDto dto)
    {
        try
        {
            var (success, message) = await enrollmentService.UpdateEnrollmentStatusAsync(enrollmentId, dto.Status);
            if (!success) return NotFound(new { message });

            await _audit.LogAsync(CallerId, dto.Status ? "EnrollmentStatus:Approved" : "EnrollmentStatus:Waitlisted", $"Enrollment/{enrollmentId}");
            return Ok(new { message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("bulk")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> BulkEnroll(BulkEnrollmentRequestDto dto)
    {
        try
        {
            var userIdClaim = User.FindFirstValue("id");
            if (!int.TryParse(userIdClaim, out int managerId))
                return Unauthorized(new { message = "Invalid token." });

            var result = await enrollmentService.BulkEnrollAsync(dto, managerId);

            if (result.Succeeded == 0) return BadRequest(result);
            if (result.Failed > 0)     return Ok(result);
            return StatusCode(201, result);
        }
        catch (KeyNotFoundException ex)   { return NotFound(ex.Message); }
        catch (BadHttpRequestException ex) { return BadRequest(ex.Message); }
    }
}
