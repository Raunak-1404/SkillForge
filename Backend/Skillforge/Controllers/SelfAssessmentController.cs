using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skillforge.Dto;
using Skillforge.Service;
using System.Security.Claims;

namespace Skillforge.Controller
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class SelfAssessmentController : ControllerBase
    {
        private readonly ISelfAssessmentService _service;

        public SelfAssessmentController(ISelfAssessmentService service)
        {
            _service = service;
        }

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirstValue("id") ?? "0");

        // ── GET all (Manager / HR / Admin) ────────────────────────────────────
        [HttpGet]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> GetAll([FromQuery] string status = null)
        {
            try
            {
                var result = await _service.GetAllAsync(status);
                return Ok(result);
            }
            catch (Exception)
            {
                return StatusCode(500, "An internal error occurred.");
            }
        }

        // ── GET mine (Employee sees only their own) ───────────────────────────
        [HttpGet("mine")]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> GetMine()
        {
            try
            {
                var result = await _service.GetByEmployeeAsync(GetCurrentUserId());
                return Ok(result);
            }
            catch (Exception)
            {
                return StatusCode(500, "An internal error occurred.");
            }
        }

        // ── POST submit (Employee only) ───────────────────────────────────────
        [HttpPost]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Submit([FromBody] CreateSelfAssessmentDto dto)
        {
            try
            {
                var result = await _service.CreateAsync(GetCurrentUserId(), dto);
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

        // ── PATCH acknowledge (Manager / HR / Admin) ──────────────────────────
        [HttpPatch("{id:int}/acknowledge")]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> Acknowledge(int id)
        {
            try
            {
                var result = await _service.AcknowledgeAsync(id, GetCurrentUserId());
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

        // ── PATCH convert to gap (Manager / HR / Admin) ───────────────────────
        [HttpPatch("{id:int}/convert-to-gap")]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> ConvertToGap(int id)
        {
            try
            {
                var (sa, gap) = await _service.ConvertToGapAsync(id, GetCurrentUserId());
                return Ok(new { selfAssessment = sa, createdGap = gap });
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
