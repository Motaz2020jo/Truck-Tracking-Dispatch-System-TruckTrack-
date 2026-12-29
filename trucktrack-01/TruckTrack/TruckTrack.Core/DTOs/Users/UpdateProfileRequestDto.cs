namespace TruckTrack.Core.DTOs.Users;

public class UpdateProfileRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? LicenceNumber { get; set; }
    public DateTime? LicenceExpiry { get; set; }
}