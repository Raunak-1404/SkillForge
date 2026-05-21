using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skillforge.Domain;
using Skillforge.Dto;
using Skillforge.Service;
using System.Security.Claims;

namespace Skillforge.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class TeamController : ControllerBase
{
    private readonly ITeamService  _teamService;
    private readonly IAuditService _audit;

    public TeamController(ITeamService teamService, IAuditService audit)
    {
        _teamService = teamService;
        _audit       = audit;
    }

    private int GetUserId()
    {
        var claim = User.FindFirstValue("id");
        return int.Parse(claim!);
    }

    [HttpGet]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> GetMyTeams()
    {
        var teams = await _teamService.GetMyTeamsAsync(GetUserId());
        return Ok(teams);
    }

    [HttpGet("my-teams")]
    public async Task<IActionResult> GetMyMemberships()
    {
        var teams = await _teamService.GetTeamsForMemberAsync(GetUserId());
        return Ok(teams);
    }

    [HttpGet("{teamId:int}")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> GetTeam(int teamId)
    {
        var team = await _teamService.GetTeamByIdAsync(teamId, GetUserId());
        if (team == null) return NotFound();
        return Ok(team);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> CreateTeam([FromBody] CreateTeamDto dto)
    {
        var team = await _teamService.CreateTeamAsync(dto, GetUserId());
        await _audit.LogAsync(GetUserId(), "TeamCreated", $"Team/{team.TeamId} - {dto.Name}");
        return Created("", team);
    }

    [HttpPut("{teamId:int}")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> UpdateTeam(int teamId, [FromBody] UpdateTeamDto dto)
    {
        try
        {
            var team = await _teamService.UpdateTeamAsync(teamId, dto, GetUserId());
            await _audit.LogAsync(GetUserId(), "TeamUpdated", $"Team/{teamId}");
            return Ok(team);
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{teamId:int}")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> DeleteTeam(int teamId)
    {
        try
        {
            await _teamService.DeleteTeamAsync(teamId, GetUserId());
            await _audit.LogAsync(GetUserId(), "TeamDeleted", $"Team/{teamId}");
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{teamId:int}/assign-course")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> AssignCourse(int teamId, [FromBody] TeamAssignCourseDto dto)
    {
        try
        {
            await _teamService.AssignCourseToTeamAsync(teamId, dto.CourseId, dto.Deadline, GetUserId());
            await _audit.LogAsync(GetUserId(), "TeamCourseAssigned", $"Team/{teamId}/Course:{dto.CourseId}");
            return Ok(new { message = "Course assigned to team successfully." });
        }
        catch (KeyNotFoundException ex)      { return NotFound(ex.Message); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
    }

    [HttpDelete("{teamId:int}/courses/{courseId:int}")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> RemoveCourse(int teamId, int courseId)
    {
        try
        {
            await _teamService.RemoveCourseFromTeamAsync(teamId, courseId, GetUserId());
            await _audit.LogAsync(GetUserId(), "TeamCourseRemoved", $"Team/{teamId}/Course:{courseId}");
            return Ok(new { message = "Course removed from team." });
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
    }

    [HttpGet("{teamId:int}/attendance")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> GetTeamAttendance(int teamId)
    {
        try
        {
            var result = await _teamService.GetTeamAttendanceAsync(teamId, GetUserId());
            return Ok(result);
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
    }

    [HttpPatch("{teamId:int}/members/{employeeId:int}/courses/{courseId:int}/withdraw")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> WithdrawMember(int teamId, int employeeId, int courseId)
    {
        try
        {
            await _teamService.WithdrawMemberAsync(teamId, employeeId, courseId, GetUserId());
            await _audit.LogAsync(GetUserId(), "MemberWithdrawn", $"Team/{teamId}/Employee:{employeeId}/Course:{courseId}");
            return Ok(new { message = "Member withdrawn from course." });
        }
        catch (KeyNotFoundException ex)      { return NotFound(ex.Message); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
    }

    [HttpPatch("{teamId:int}/members/{employeeId:int}/courses/{courseId:int}/complete")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> CompleteMember(int teamId, int employeeId, int courseId)
    {
        try
        {
            await _teamService.CompleteMemberAsync(teamId, employeeId, courseId, GetUserId());
            await _audit.LogAsync(GetUserId(), "MemberCompleted", $"Team/{teamId}/Employee:{employeeId}/Course:{courseId}");
            return Ok(new { message = "Member enrollment marked as complete." });
        }
        catch (KeyNotFoundException ex)      { return NotFound(ex.Message); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
    }

    [HttpPatch("{teamId:int}/courses/{courseId:int}/deadline")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> SetDeadline(int teamId, int courseId, [FromBody] SetDeadlineDto dto)
    {
        try
        {
            await _teamService.SetDeadlineAsync(teamId, courseId, dto.Deadline, GetUserId());
            await _audit.LogAsync(GetUserId(), "DeadlineSet", $"Team/{teamId}/Course:{courseId}");
            return Ok(new { message = "Deadline updated." });
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
    }

    [HttpPost("{teamId:int}/members/{employeeId:int}/assign-course")]
    [Authorize(Roles = nameof(UserRole.Manager))]
    public async Task<IActionResult> AssignCourseToMember(int teamId, int employeeId, [FromBody] TeamAssignCourseToMemberDto dto)
    {
        try
        {
            var alreadyEnrolled = await _teamService.AssignCourseToMemberAsync(teamId, employeeId, dto.CourseId, GetUserId());
            await _audit.LogAsync(GetUserId(), "MemberCourseAssigned", $"Team/{teamId}/Employee:{employeeId}/Course:{dto.CourseId}");
            return Ok(new
            {
                message = alreadyEnrolled
                    ? "This member is already enrolled in the selected course. The course has been added to the team's tracking."
                    : "Course assigned to member successfully.",
                alreadyEnrolled
            });
        }
        catch (KeyNotFoundException ex)      { return NotFound(ex.Message); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
    }
}
