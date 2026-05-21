using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Skillforge.Domain;

public enum SkillGapLevel
{
    Low,
    Medium,
    High
}

[Table("SkillGap")]
public class SkillGap
{
    [Key]
    public int SkillGapID { get; set; }

    [Required]
    [Column(TypeName = "INT")]
    public int EmployeeID { get; set; }
    [ForeignKey("EmployeeID")]
    public virtual User Employee { get; set; }

    [Required]
    public int CompetencyID { get; set; }
    [ForeignKey("CompetencyID")]
    public virtual Competency Competency { get; set; }

    [Required]
    public SkillGapLevel GapLevel { get; set; }

    [Required]
    [Column(TypeName = "DATETIME")]
    public DateTime DateIdentified { get; set; }

    // ── Lifecycle tracking ────────────────────────────────────────────────────
    /// <summary>Open → InProgress (training assigned) → Closed</summary>
    [Required]
    [Column(TypeName = "VARCHAR(20)")]
    public string Status { get; set; } = "Open";

    // ── Training assignment ───────────────────────────────────────────────────
    public int? TrainingCourseID { get; set; }
    [ForeignKey("TrainingCourseID")]
    public virtual Course TrainingCourse { get; set; }

    [Column(TypeName = "DATETIME")]
    public DateTime? TrainingAssignedDate { get; set; }

    // ── Gap closure ───────────────────────────────────────────────────────────
    [Column(TypeName = "DATETIME")]
    public DateTime? ClosedDate { get; set; }

    public int? ClosedByUserID { get; set; }
    [ForeignKey("ClosedByUserID")]
    public virtual User ClosedBy { get; set; }

    [Column(TypeName = "VARCHAR(500)")]
    public string ClosureNote { get; set; }
}
