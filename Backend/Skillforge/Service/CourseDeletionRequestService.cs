using Skillforge.Domain;
using Skillforge.Dto;
using Skillforge.Repository;

namespace Skillforge.Service
{
    public class CourseDeletionRequestService : ICourseDeletionRequestService
    {
        private readonly ICourseDeletionRequestRepository _repo;
        private readonly ICourseRepository _courseRepo;

        public CourseDeletionRequestService(
            ICourseDeletionRequestRepository repo,
            ICourseRepository courseRepo)
        {
            _repo       = repo;
            _courseRepo = courseRepo;
        }

        public async Task<CourseDeletionRequestResponseDto> CreateRequestAsync(int courseId, int trainerId, string reason)
        {
            bool alreadyPending = await _repo.HasPendingRequestAsync(courseId);
            if (alreadyPending)
                throw new InvalidOperationException("A deletion request for this course is already pending admin review.");

            var request = new CourseDeletionRequest
            {
                CourseID              = courseId,
                RequestedByTrainerID  = trainerId,
                Reason                = reason,
                Status                = "Pending",
                RequestedAt           = DateTime.UtcNow
            };

            await _repo.AddAsync(request);
            await _repo.SaveAsync();

            var saved = await _repo.GetByIdAsync(request.RequestID);
            return ToDto(saved!);
        }

        public async Task<List<CourseDeletionRequestResponseDto>> GetPendingAsync()
        {
            var list = await _repo.GetPendingAsync();
            return list.Select(ToDto).ToList();
        }

        public async Task<List<CourseDeletionRequestResponseDto>> GetMyRequestsAsync(int trainerId)
        {
            var list = await _repo.GetByTrainerAsync(trainerId);
            return list.Select(ToDto).ToList();
        }

        public async Task<CourseDeletionRequestResponseDto> ReviewAsync(int requestId, int adminId, bool approve, string? adminNote)
        {
            var request = await _repo.GetByIdAsync(requestId)
                ?? throw new KeyNotFoundException("Deletion request not found.");

            if (request.Status != "Pending")
                throw new InvalidOperationException("This request has already been reviewed.");

            request.Status            = approve ? "Approved" : "Rejected";
            request.ReviewedByAdminID = adminId;
            request.ReviewedAt        = DateTime.UtcNow;
            request.AdminNote         = adminNote;

            await _repo.SaveAsync();

            if (approve)
                await _courseRepo.DeleteCourseAsync(request.CourseID);

            return ToDto(request);
        }

        private static CourseDeletionRequestResponseDto ToDto(CourseDeletionRequest r) => new()
        {
            RequestID            = r.RequestID,
            CourseID             = r.CourseID,
            CourseTitle          = r.Course?.Title ?? string.Empty,
            RequestedByTrainerID = r.RequestedByTrainerID,
            TrainerName          = r.RequestedByTrainer?.Name ?? string.Empty,
            Reason               = r.Reason,
            Status               = r.Status,
            RequestedAt          = r.RequestedAt,
            ReviewedByAdminName  = r.ReviewedByAdmin?.Name,
            ReviewedAt           = r.ReviewedAt,
            AdminNote            = r.AdminNote
        };
    }
}
