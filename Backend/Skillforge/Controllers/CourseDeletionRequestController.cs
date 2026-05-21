using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skillforge.Dto;
using Skillforge.Service;

namespace Skillforge.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class CourseDeletionRequestController : ControllerBase
    {
        private readonly ICourseDeletionRequestService _service;

        public CourseDeletionRequestController(ICourseDeletionRequestService service)
        {
            _service = service;
        }

        // Trainer submits a deletion request for their course
        [HttpPost("{courseId:int}")]
        [Authorize(Roles = "Trainer")]
        public async Task<IActionResult> RequestDeletion(int courseId, [FromBody] CreateDeletionRequestDto dto)
        {
            var userIdClaim = User.FindFirstValue("id");
            if (!int.TryParse(userIdClaim, out int trainerId))
                return Unauthorized(new { message = "Invalid token." });

            try
            {
                var result = await _service.CreateRequestAsync(courseId, trainerId, dto.Reason ?? string.Empty);
                return StatusCode(201, result);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // Trainer views their own deletion requests
        [HttpGet("mine")]
        [Authorize(Roles = "Trainer")]
        public async Task<IActionResult> GetMyRequests()
        {
            var userIdClaim = User.FindFirstValue("id");
            if (!int.TryParse(userIdClaim, out int trainerId))
                return Unauthorized(new { message = "Invalid token." });

            var result = await _service.GetMyRequestsAsync(trainerId);
            return Ok(result);
        }

        // Admin views all pending requests
        [HttpGet("pending")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetPending()
        {
            var result = await _service.GetPendingAsync();
            return Ok(result);
        }

        // Admin approves or rejects a request
        [HttpPatch("{requestId:int}/review")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Review(int requestId, [FromBody] ReviewDeletionRequestDto dto)
        {
            var userIdClaim = User.FindFirstValue("id");
            if (!int.TryParse(userIdClaim, out int adminId))
                return Unauthorized(new { message = "Invalid token." });

            try
            {
                var result = await _service.ReviewAsync(requestId, adminId, dto.Approve, dto.AdminNote);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
