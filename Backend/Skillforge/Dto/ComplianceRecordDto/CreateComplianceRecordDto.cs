using System.ComponentModel.DataAnnotations;

namespace Skillforge.Dto.ComplianceRecordDto;

public class CreateComplianceRecordDto
{
    [Required]
    public int EmployeeId { get; set; }

    [Required]
    public int CertificationId { get; set; }

    [Required]
    public bool Status { get; set; }

    public DateTime? Date { get; set; }
}
