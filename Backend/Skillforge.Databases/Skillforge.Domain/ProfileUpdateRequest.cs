using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Skillforge.Domain;

[Table("ProfileUpdateRequest")]
public class ProfileUpdateRequest
{
    [Key]
    public int RequestID { get; set; }

    public int UserID { get; set; }
    [ForeignKey("UserID")]
    public virtual User RequestedByUser { get; set; } = null!;

    [Column(TypeName = "VARCHAR(100)")]
    public string? RequestedName { get; set; }

    [Column(TypeName = "VARCHAR(10)")]
    public string? RequestedPhone { get; set; }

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
