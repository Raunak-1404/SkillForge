using Skillforge.Domain;
using Skillforge.Dto.ProfileUpdateRequestDto;
using Skillforge.Repository;

namespace Skillforge.Service;

public class ProfileUpdateRequestService : IProfileUpdateRequestService
{
    private readonly IProfileUpdateRequestRepository _repo;
    private readonly IUserRepository                 _userRepo;
    private readonly INotificationService            _notification;

    public ProfileUpdateRequestService(
        IProfileUpdateRequestRepository repo,
        IUserRepository userRepo,
        INotificationService notification)
    {
        _repo         = repo;
        _userRepo     = userRepo;
        _notification = notification;
    }

    public async Task<(bool Success, string Message)> CreateRequestAsync(int userId, CreateProfileUpdateRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RequestedName) && string.IsNullOrWhiteSpace(dto.RequestedPhone))
            return (false, "At least one field (name or phone) must be provided.");

        var existing = await _repo.GetPendingByUserAsync(userId);
        if (existing is not null)
            return (false, "You already have a pending profile update request. Please wait for admin approval.");

        var request = new ProfileUpdateRequest
        {
            UserID        = userId,
            RequestedName  = string.IsNullOrWhiteSpace(dto.RequestedName)  ? null : dto.RequestedName.Trim(),
            RequestedPhone = string.IsNullOrWhiteSpace(dto.RequestedPhone) ? null : dto.RequestedPhone.Trim(),
            Status        = "Pending",
            RequestedAt   = DateTime.UtcNow
        };
        await _repo.AddAsync(request);

        // Notify all admins
        await _notification.NotifyAdminProfileUpdateRequestedAsync(userId);

        return (true, "Profile update request submitted. Awaiting admin approval.");
    }

    public async Task<ProfileUpdateRequestResponseDto?> GetMyPendingAsync(int userId)
    {
        var list = await _repo.GetByUserAsync(userId);
        var latest = list.FirstOrDefault();
        return latest is null ? null : Map(latest);
    }

    public async Task<List<ProfileUpdateRequestResponseDto>> GetPendingAsync()
    {
        var list = await _repo.GetPendingAsync();
        return list.Select(Map).ToList();
    }

    public async Task<(bool Success, string Message)> ReviewAsync(int requestId, int adminId, ReviewProfileUpdateRequestDto dto)
    {
        var request = await _repo.GetByIdAsync(requestId);
        if (request is null)                return (false, "Request not found.");
        if (request.Status != "Pending")    return (false, "This request has already been reviewed.");

        request.Status           = dto.Approve ? "Approved" : "Rejected";
        request.ReviewedByAdminID = adminId;
        request.ReviewedAt       = DateTime.UtcNow;
        request.AdminNote        = dto.AdminNote;

        if (dto.Approve)
        {
            var user = await _userRepo.GetUserByIdAsync(request.UserID);
            if (user is not null)
            {
                if (!string.IsNullOrWhiteSpace(request.RequestedName))  user.Name  = request.RequestedName;
                if (!string.IsNullOrWhiteSpace(request.RequestedPhone)) user.Phone = request.RequestedPhone;
                await _userRepo.UpdateUser(user);
            }
        }

        await _repo.UpdateAsync(request);
        await _notification.NotifyProfileUpdateReviewedAsync(request.UserID, dto.Approve, dto.AdminNote);

        return (true, dto.Approve ? "Request approved and profile updated." : "Request rejected.");
    }

    private static ProfileUpdateRequestResponseDto Map(ProfileUpdateRequest r) => new()
    {
        RequestID       = r.RequestID,
        UserID          = r.UserID,
        UserName        = r.RequestedByUser?.Name  ?? string.Empty,
        UserEmail       = r.RequestedByUser?.Email ?? string.Empty,
        UserRole        = r.RequestedByUser?.Role.ToString() ?? string.Empty,
        RequestedName   = r.RequestedName,
        RequestedPhone  = r.RequestedPhone,
        Status          = r.Status,
        RequestedAt     = r.RequestedAt,
        AdminNote       = r.AdminNote,
        ReviewedAt      = r.ReviewedAt,
        ReviewedByAdmin = r.ReviewedByAdmin?.Name
    };
}
