using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skillforge.Dto.ProfileUpdateRequestDto;
using Skillforge.Service;
using System.Security.Claims;

namespace Skillforge.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class ProfileUpdateRequestController : ControllerBase
{
    private readonly IProfileUpdateRequestService _service;
    private readonly IAuditService                _audit;

    public ProfileUpdateRequestController(IProfileUpdateRequestService service, IAuditService audit)
    {
        _service = service;
        _audit   = audit;
    }

    private int? CallerId =>
        int.TryParse(User.FindFirstValue("id"), out int id) ? id : null;

    /// <summary>Non-admin users submit a profile update request.</summary>
    [HttpPost]
    [Authorize(Roles = "Employee,Trainer,Manager,HR")]
    public async Task<IActionResult> CreateRequest([FromBody] CreateProfileUpdateRequestDto dto)
    {
        var callerId = CallerId;
        if (callerId is null) return Unauthorized();

        var (success, message) = await _service.CreateRequestAsync(callerId.Value, dto);
        if (!success) return BadRequest(new { message });

        await _audit.LogAsync(callerId, "ProfileUpdateRequested", $"ProfileUpdateRequest/User:{callerId}");
        return Ok(new { message });
    }

    /// <summary>Returns the latest request for the calling user.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Employee,Trainer,Manager,HR")]
    public async Task<IActionResult> GetMyRequest()
    {
        var callerId = CallerId;
        if (callerId is null) return Unauthorized();

        var result = await _service.GetMyPendingAsync(callerId.Value);
        return Ok(result);
    }

    /// <summary>Returns all pending requests (Admin only).</summary>
    [HttpGet("pending")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetPending()
    {
        var list = await _service.GetPendingAsync();
        return Ok(list);
    }

    /// <summary>Admin approves or rejects a request.</summary>
    [HttpPatch("{requestId:int}/review")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Review(int requestId, [FromBody] ReviewProfileUpdateRequestDto dto)
    {
        var adminId = CallerId;
        if (adminId is null) return Unauthorized();

        var (success, message) = await _service.ReviewAsync(requestId, adminId.Value, dto);
        if (!success) return BadRequest(new { message });

        var action = dto.Approve ? "ProfileUpdateApproved" : "ProfileUpdateRejected";
        await _audit.LogAsync(adminId, action, $"ProfileUpdateRequest/{requestId}");
        return Ok(new { message });
    }
}
