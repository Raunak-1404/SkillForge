using Skillforge.Dto.ProfileUpdateRequestDto;

namespace Skillforge.Service;

public interface IProfileUpdateRequestService
{
    /// <summary>Submit a profile update request. Fails if the user already has a pending request.</summary>
    Task<(bool Success, string Message)> CreateRequestAsync(int userId, CreateProfileUpdateRequestDto dto);

    /// <summary>Returns the pending request for the calling user (null if none).</summary>
    Task<ProfileUpdateRequestResponseDto?> GetMyPendingAsync(int userId);

    /// <summary>Returns all pending requests (Admin only).</summary>
    Task<List<ProfileUpdateRequestResponseDto>> GetPendingAsync();

    /// <summary>Admin approves or rejects a request. Applies changes to the user when approved.</summary>
    Task<(bool Success, string Message)> ReviewAsync(int requestId, int adminId, ReviewProfileUpdateRequestDto dto);
}
