using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Skillforge.Domain;

[Table("CourseDeletionRequest")]
public class CourseDeletionRequest
{
    [Key]
    public int RequestID { get; set; }

    public int CourseID { get; set; }
    [ForeignKey("CourseID")]
    public virtual Course Course { get; set; }

    public int RequestedByTrainerID { get; set; }
    [ForeignKey("RequestedByTrainerID")]
    public virtual User RequestedByTrainer { get; set; }

    [Column(TypeName = "VARCHAR(500)")]
    public string Reason { get; set; } = string.Empty;

    [Column(TypeName = "VARCHAR(20)")]
    public string Status { get; set; } = "Pending"; // Pending | Approved | Rejected

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    public int? ReviewedByAdminID { get; set; }
    [ForeignKey("ReviewedByAdminID")]
    public virtual User? ReviewedByAdmin { get; set; }

    public DateTime? ReviewedAt { get; set; }

    [Column(TypeName = "VARCHAR(500)")]
    public string? AdminNote { get; set; }
}
