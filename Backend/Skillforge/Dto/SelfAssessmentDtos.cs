using Skillforge.Domain;

namespace Skillforge.Dto
{
    public class CreateSelfAssessmentDto
    {
        public int CompetencyId { get; set; }
        public CompetencyLevel SelfRatedLevel { get; set; }
        public string Notes { get; set; }
        public DateTime DateAssessed { get; set; }
    }

    public class SelfAssessmentResponseDto
    {
        public int SelfAssessmentID { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public int CompetencyId { get; set; }
        public string CompetencyName { get; set; }
        public string SelfRatedLevel { get; set; }
        public string Notes { get; set; }
        public DateTime DateAssessed { get; set; }
        /// <summary>Pending | Acknowledged | ConvertedToGap</summary>
        public string Status { get; set; }
        public string AcknowledgedByName { get; set; }
        public DateTime? AcknowledgedDate { get; set; }
    }

    public class AcknowledgeSelfAssessmentDto
    {
        /// <summary>Optional note from the manager when acknowledging.</summary>
        public string Note { get; set; }
    }
}
