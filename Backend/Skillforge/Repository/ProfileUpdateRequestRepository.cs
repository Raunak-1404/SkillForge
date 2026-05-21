using Microsoft.EntityFrameworkCore;
using Skillforge.Data;
using Skillforge.Domain;

namespace Skillforge.Repository;

public class ProfileUpdateRequestRepository : IProfileUpdateRequestRepository
{
    private readonly SkillForgeDB _context;

    public ProfileUpdateRequestRepository(SkillForgeDB context)
    {
        _context = context;
    }

    public async Task AddAsync(ProfileUpdateRequest request)
    {
        await _context.ProfileUpdateRequests.AddAsync(request);
        await _context.SaveChangesAsync();
    }

    public Task<ProfileUpdateRequest?> GetByIdAsync(int requestId)
        => _context.ProfileUpdateRequests
            .Include(r => r.RequestedByUser)
            .Include(r => r.ReviewedByAdmin)
            .FirstOrDefaultAsync(r => r.RequestID == requestId);

    public Task<ProfileUpdateRequest?> GetPendingByUserAsync(int userId)
        => _context.ProfileUpdateRequests
            .FirstOrDefaultAsync(r => r.UserID == userId && r.Status == "Pending");

    public Task<List<ProfileUpdateRequest>> GetPendingAsync()
        => _context.ProfileUpdateRequests
            .Include(r => r.RequestedByUser)
            .Where(r => r.Status == "Pending")
            .OrderBy(r => r.RequestedAt)
            .ToListAsync();

    public Task<List<ProfileUpdateRequest>> GetByUserAsync(int userId)
        => _context.ProfileUpdateRequests
            .Include(r => r.ReviewedByAdmin)
            .Where(r => r.UserID == userId)
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync();

    public async Task UpdateAsync(ProfileUpdateRequest request)
    {
        _context.ProfileUpdateRequests.Update(request);
        await _context.SaveChangesAsync();
    }
}
