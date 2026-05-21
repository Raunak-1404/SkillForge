using System.ComponentModel.DataAnnotations;

namespace Skillforge.Dto.ProfileUpdateRequestDto;

public class CreateProfileUpdateRequestDto
{
    [MaxLength(100)]
    public string? RequestedName { get; set; }

    [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone must be exactly 10 digits.")]
    [MaxLength(10)]
    public string? RequestedPhone { get; set; }
}
