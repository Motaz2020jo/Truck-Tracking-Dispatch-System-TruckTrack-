namespace TruckTrack.Core.DTOs.Users;

public class UserResponseDto
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? LicenceNumber { get; set; }
    public DateTime? LicenceExpiry { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
}