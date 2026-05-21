using Skillforge.Domain;

namespace Skillforge.Repository;

public interface IProfileUpdateRequestRepository
{
    Task AddAsync(ProfileUpdateRequest request);
    Task<ProfileUpdateRequest?> GetByIdAsync(int requestId);
    Task<ProfileUpdateRequest?> GetPendingByUserAsync(int userId);
    Task<List<ProfileUpdateRequest>> GetPendingAsync();
    Task<List<ProfileUpdateRequest>> GetByUserAsync(int userId);
    Task UpdateAsync(ProfileUpdateRequest request);
}
