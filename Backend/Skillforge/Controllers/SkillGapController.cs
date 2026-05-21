using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skillforge.Dto;
using Skillforge.Service;
using System.Security.Claims;

namespace Skillforge.Controller
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class SkillGapController : ControllerBase
    {
        private readonly ISkillGapService _skillGapService;

        public SkillGapController(ISkillGapService skillGapService)
        {
            _skillGapService = skillGapService;
        }

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirstValue("id") ?? "0");

        // ── GET all (filtered) ────────────────────────────────────────────────
        [HttpGet]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> GetSkillGaps(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int? employeeId,
            [FromQuery] int? competencyId,
            [FromQuery] int? gapLevel,
            [FromQuery] string status = null)
        {
            if (startDate.HasValue && endDate.HasValue && endDate < startDate)
                return BadRequest("End date cannot be earlier than the start date.");

            try
            {
                var result = await _skillGapService.GetFilteredGapsAsync(
                    startDate, endDate, employeeId, competencyId, gapLevel, status);
                return Ok(result);
            }
            catch (Exception)
            {
                return StatusCode(500, "An internal error occurred.");
            }
        }

        // ── GET by employee ───────────────────────────────────────────────────
        [HttpGet("employee/{employeeId:int}")]
        [Authorize(Roles = "Employee,Manager,HR,Admin")]
        public async Task<IActionResult> GetGapsByEmployee(int employeeId)
        {
            // Employees can only see their own gaps
            var role = User.FindFirstValue("role");
            if (role == "Employee" && GetCurrentUserId() != employeeId)
                return Forbid();

            try
            {
                var result = await _skillGapService.GetGapsByEmployeeAsync(employeeId);
                return Ok(result);
            }
            catch (Exception)
            {
                return StatusCode(500, "An internal error occurred.");
            }
        }

        // ── GET escalated (High + Open + 90 days) ────────────────────────────
        [HttpGet("escalated")]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> GetEscalatedGaps()
        {
            try
            {
                var result = await _skillGapService.GetEscalatedGapsAsync();
                return Ok(result);
            }
            catch (Exception)
            {
                return StatusCode(500, "An internal error occurred.");
            }
        }

        // ── POST create ───────────────────────────────────────────────────────
        /// <summary>Manager, HR, and Admin can all log skill gaps.</summary>
        [HttpPost]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> CreateSkillGap([FromBody] CreateSkillGapDto dto)
        {
            try
            {
                var result = await _skillGapService.CreateSkillGapAsync(dto);
                return StatusCode(201, result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ── PATCH assign training ─────────────────────────────────────────────
        [HttpPatch("{id:int}/assign-training")]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> AssignTraining(int id, [FromBody] AssignTrainingToGapDto dto)
        {
            try
            {
                var result = await _skillGapService.AssignTrainingAsync(id, dto);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ── PATCH close gap ───────────────────────────────────────────────────
        [HttpPatch("{id:int}/close")]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> CloseGap(int id, [FromBody] CloseSkillGapDto dto)
        {
            try
            {
                var result = await _skillGapService.CloseGapAsync(id, GetCurrentUserId(), dto);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ── DELETE ────────────────────────────────────────────────────────────
        /// <summary>Manager, HR, and Admin can delete gaps.</summary>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> DeleteSkillGap(int id)
        {
            try
            {
                bool deleted = await _skillGapService.DeleteSkillGapAsync(id);
                if (!deleted) return NotFound(new { message = "Skill gap not found." });
                return Ok(new { message = "Skill gap deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
