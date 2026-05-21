namespace Skillforge.Dto.ProfileUpdateRequestDto;

public class ProfileUpdateRequestResponseDto
{
    public int RequestID       { get; set; }
    public int UserID          { get; set; }
    public string UserName     { get; set; } = string.Empty;
    public string UserEmail    { get; set; } = string.Empty;
    public string UserRole     { get; set; } = string.Empty;
    public string? RequestedName  { get; set; }
    public string? RequestedPhone { get; set; }
    public string Status          { get; set; } = "Pending";
    public DateTime RequestedAt   { get; set; }
    public string? AdminNote      { get; set; }
    public DateTime? ReviewedAt   { get; set; }
    public string? ReviewedByAdmin { get; set; }
}
