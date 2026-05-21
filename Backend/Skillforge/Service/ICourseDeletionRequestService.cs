using Skillforge.Dto;

namespace Skillforge.Service
{
    public interface ICourseDeletionRequestService
    {
        Task<CourseDeletionRequestResponseDto> CreateRequestAsync(int courseId, int trainerId, string reason);
        Task<List<CourseDeletionRequestResponseDto>> GetPendingAsync();
        Task<List<CourseDeletionRequestResponseDto>> GetMyRequestsAsync(int trainerId);
        Task<CourseDeletionRequestResponseDto> ReviewAsync(int requestId, int adminId, bool approve, string? adminNote);
    }
}
