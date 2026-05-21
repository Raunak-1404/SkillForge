namespace Skillforge.Dto
{
    public class SkillGapResponseDto
    {
        public int SkillGapID { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string CompetencyName { get; set; }
        public string GapLevel { get; set; }
        public DateTime DateIdentified { get; set; }

        // ── Lifecycle ─────────────────────────────────────────────────────────
        /// <summary>Open | InProgress | Closed</summary>
        public string Status { get; set; }
        public string TrainingCourseName { get; set; }
        public DateTime? TrainingAssignedDate { get; set; }
        public DateTime? ClosedDate { get; set; }
        public string ClosedByName { get; set; }
        public string ClosureNote { get; set; }

        /// <summary>High gap open 90+ days with no training assigned.</summary>
        public bool IsEscalated { get; set; }
    }

    public class CloseSkillGapDto
    {
        public string ClosureNote { get; set; }
    }

    public class AssignTrainingToGapDto
    {
        public int CourseId { get; set; }
    }
}
