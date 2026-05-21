namespace Skillforge.Dto
{
    public class CreateDeletionRequestDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    public class ReviewDeletionRequestDto
    {
        public bool Approve { get; set; }
        public string? AdminNote { get; set; }
    }

    public class CourseDeletionRequestResponseDto
    {
        public int RequestID { get; set; }
        public int CourseID { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public int RequestedByTrainerID { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public string? ReviewedByAdminName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? AdminNote { get; set; }
    }
}
