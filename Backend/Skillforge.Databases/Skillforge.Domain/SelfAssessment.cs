using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Skillforge.Domain;

[Table("SelfAssessment")]
public class SelfAssessment
{
    [Key]
    public int SelfAssessmentID { get; set; }

    [Required]
    public int EmployeeID { get; set; }
    [ForeignKey("EmployeeID")]
    public virtual User Employee { get; set; }

    [Required]
    public int CompetencyID { get; set; }
    [ForeignKey("CompetencyID")]
    public virtual Competency Competency { get; set; }

    /// <summary>How the employee rates their own level: Beginner / Intermediate / Advanced</summary>
    [Required]
    [Column(TypeName = "VARCHAR(15)")]
    public CompetencyLevel SelfRatedLevel { get; set; }

    [Column(TypeName = "VARCHAR(500)")]
    public string Notes { get; set; }

    [Required]
    [Column(TypeName = "DATETIME")]
    public DateTime DateAssessed { get; set; }

    /// <summary>Pending → Acknowledged (manager reviewed) | ConvertedToGap (manager created a gap from it)</summary>
    [Required]
    [Column(TypeName = "VARCHAR(20)")]
    public string Status { get; set; } = "Pending";

    public int? AcknowledgedByUserID { get; set; }
    [ForeignKey("AcknowledgedByUserID")]
    public virtual User AcknowledgedBy { get; set; }

    [Column(TypeName = "DATETIME")]
    public DateTime? AcknowledgedDate { get; set; }
}
