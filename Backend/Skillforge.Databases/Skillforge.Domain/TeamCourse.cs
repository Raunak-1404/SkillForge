using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Skillforge.Domain;

[Table("TeamCourse")]
public class TeamCourse
{
    [Key]
    [Column(TypeName = "INT")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int TeamCourseID { get; set; }

    [Column(TypeName = "INT")]
    [Required]
    public int TeamID { get; set; }

    [Column(TypeName = "INT")]
    [Required]
    public int CourseID { get; set; }

    [ForeignKey("TeamID")]
    public virtual Team TeamNavigation { get; set; } = null!;

    [Column(TypeName = "DATETIME")]
    public DateTime? Deadline { get; set; }

    [ForeignKey("CourseID")]
    public virtual Course CourseNavigation { get; set; } = null!;
}
