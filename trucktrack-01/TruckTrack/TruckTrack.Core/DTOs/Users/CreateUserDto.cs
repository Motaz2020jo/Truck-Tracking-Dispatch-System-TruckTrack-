namespace TruckTrack.Core.DTOs.Users;

public class CreateUserDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string TemporaryPassword { get; set; } = string.Empty;
    public string? LicenceNumber { get; set; }
    public DateTime? LicenceExpiry { get; set; }
}