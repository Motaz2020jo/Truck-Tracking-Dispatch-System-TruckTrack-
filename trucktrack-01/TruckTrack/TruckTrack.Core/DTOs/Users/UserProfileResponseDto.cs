namespace TruckTrack.Core.DTOs.Users;

public class UserProfileResponseDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? LicenceNumber { get; set; }
    public DateTime? LicenceExpiry { get; set; }
}