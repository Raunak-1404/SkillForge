using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Skillforge.Dto;
using Skillforge.Service;
using Skillforge.Utility;
using Skillforge.Domain;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Skillforge.Controller
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserService   _userService;
        private readonly IAuditService  _audit;

        public UserController(IUserService userService, IAuditService audit)
        {
            _userService = userService;
            _audit       = audit;
        }

        private int? CallerId =>
            int.TryParse(User.FindFirstValue("id"), out int id) ? id : null;

        [HttpGet("GetAll")]
        [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Manager)},{nameof(UserRole.HR)}")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                List<UserResponseDto> users = await _userService.GetAllUsersAsync();
                return Ok(users);
            }
            catch (Exception ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpPut("update/{id}")]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                bool updated = await _userService.UpdateUser(id, request);
                if (!updated)
                    return NotFound(UpdateMessages.NotFound);

                await _audit.LogAsync(CallerId, "UserUpdated", $"User/{id}");
                return Ok(UpdateMessages.success);
            }
            catch (Exception)
            {
                return StatusCode(500, UpdateMessages.Error);
            }
        }

        [HttpPost("Register")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UserRegister(UserRequestDto userRequestDto)
        {
            try
            {
                var (success, errorMessage) = await _userService.UserRegisterAsync(userRequestDto);
                if (!success)
                    return BadRequest(new { message = errorMessage });

                await _audit.LogAsync(CallerId, "UserRegistered", $"User/Register - Email:{userRequestDto.Email} Role:{userRequestDto.Role}");
                return StatusCode(201, new { message = "User registered successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPatch("{id}/status")]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<IActionResult> UpdateUserStatus(int id, [FromBody] UpdateStatusDto request)
        {
            try
            {
                bool updated = await _userService.UpdateUserStatus(id, request.Status);
                if (!updated)
                    return NotFound("User not found.");

                await _audit.LogAsync(CallerId, request.Status ? "UserActivated" : "UserDeactivated", $"User/{id}");
                return Ok(new { message = "User status updated successfully." });
            }
            catch (Exception)
            {
                return StatusCode(500, "An internal server error occurred.");
            }
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMe()
        {
            var userIdClaim = User.FindFirstValue("id");
            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized(new { message = "Invalid token." });

            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
                return NotFound(new { message = "User not found." });

            return Ok(user);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<IActionResult> GetUserById(int id)
        {
            if (id <= 0)
                return BadRequest(new { message = "Invalid user ID." });

            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { message = "User not found." });

            return Ok(user);
        }

        [HttpDelete("{userId}")]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            try
            {
                if (userId <= 0)
                    return BadRequest("Invalid User ID");

                var deleted = await _userService.DeleteUser(userId);
                if (!deleted)
                    return NotFound(new { message = DeleteUserMessages.Delete.NotFound });

                await _audit.LogAsync(CallerId, "UserDeleted", $"User/{userId}");
                return Ok(new { message = DeleteUserMessages.Delete.Success });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
