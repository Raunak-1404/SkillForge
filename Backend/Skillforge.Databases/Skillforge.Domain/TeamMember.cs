using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Skillforge.Domain;

[Table("TeamMember")]
public class TeamMember
{
    [Key]
    [Column(TypeName = "INT")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int TeamMemberID { get; set; }

    [Column(TypeName = "INT")]
    [Required]
    public int TeamID { get; set; }

    [Column(TypeName = "INT")]
    [Required]
    public int EmployeeID { get; set; }

    [ForeignKey("TeamID")]
    public virtual Team TeamNavigation { get; set; } = null!;

    [ForeignKey("EmployeeID")]
    public virtual User EmployeeNavigation { get; set; } = null!;
}
