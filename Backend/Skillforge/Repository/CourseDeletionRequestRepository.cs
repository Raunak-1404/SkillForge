using Microsoft.EntityFrameworkCore;
using Skillforge.Data;
using Skillforge.Domain;

namespace Skillforge.Repository
{
    public class CourseDeletionRequestRepository : ICourseDeletionRequestRepository
    {
        private readonly SkillForgeDB _context;
        public CourseDeletionRequestRepository(SkillForgeDB context)
        {
            _context = context;
        }

        public async Task<CourseDeletionRequest?> GetByIdAsync(int id)
        {
            return await _context.CourseDeletionRequests
                .Include(r => r.Course)
                .Include(r => r.RequestedByTrainer)
                .Include(r => r.ReviewedByAdmin)
                .FirstOrDefaultAsync(r => r.RequestID == id);
        }

        public async Task<List<CourseDeletionRequest>> GetAllAsync()
        {
            return await _context.CourseDeletionRequests
                .Include(r => r.Course)
                .Include(r => r.RequestedByTrainer)
                .Include(r => r.ReviewedByAdmin)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();
        }

        public async Task<List<CourseDeletionRequest>> GetPendingAsync()
        {
            return await _context.CourseDeletionRequests
                .Include(r => r.Course)
                .Include(r => r.RequestedByTrainer)
                .Where(r => r.Status == "Pending")
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();
        }

        public async Task<List<CourseDeletionRequest>> GetByTrainerAsync(int trainerId)
        {
            return await _context.CourseDeletionRequests
                .Include(r => r.Course)
                .Include(r => r.ReviewedByAdmin)
                .Where(r => r.RequestedByTrainerID == trainerId)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();
        }

        public async Task<bool> HasPendingRequestAsync(int courseId)
        {
            return await _context.CourseDeletionRequests
                .AnyAsync(r => r.CourseID == courseId && r.Status == "Pending");
        }

        public async Task AddAsync(CourseDeletionRequest request)
        {
            await _context.CourseDeletionRequests.AddAsync(request);
        }

        public async Task SaveAsync() => await _context.SaveChangesAsync();
    }
}
