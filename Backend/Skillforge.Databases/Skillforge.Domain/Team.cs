using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Skillforge.Domain;

[Table("Team")]
public class Team
{
    [Key]
    [Column(TypeName = "INT")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int TeamID { get; set; }

    [Column(TypeName = "VARCHAR(100)")]
    [Required]
    public string Name { get; set; } = string.Empty;

    [Column(TypeName = "VARCHAR(255)")]
    public string? Description { get; set; }

    [Column(TypeName = "INT")]
    [Required]
    public int ManagerID { get; set; }

    [ForeignKey("ManagerID")]
    public virtual User ManagerNavigation { get; set; } = null!;

    public virtual ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
    public virtual ICollection<TeamCourse> AssignedCourses { get; set; } = new List<TeamCourse>();
}
