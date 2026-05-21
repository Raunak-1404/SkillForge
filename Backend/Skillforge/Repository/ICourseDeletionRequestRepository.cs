using Skillforge.Domain;

namespace Skillforge.Repository
{
    public interface ICourseDeletionRequestRepository
    {
        Task<CourseDeletionRequest?> GetByIdAsync(int id);
        Task<List<CourseDeletionRequest>> GetAllAsync();
        Task<List<CourseDeletionRequest>> GetPendingAsync();
        Task<List<CourseDeletionRequest>> GetByTrainerAsync(int trainerId);
        Task<bool> HasPendingRequestAsync(int courseId);
        Task AddAsync(CourseDeletionRequest request);
        Task SaveAsync();
    }
}
