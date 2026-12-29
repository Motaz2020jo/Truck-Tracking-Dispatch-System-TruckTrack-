using TruckTrack.Core.DTOs.Users;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Mappings;

public static class UserMapper
{
    public static User ToEntity(CreateUserDto dto, string passwordHash)
    {
        DateTime? licenceExpiryUtc = dto.LicenceExpiry.HasValue
            ? dto.LicenceExpiry.Value.Kind switch
            {
                DateTimeKind.Utc => dto.LicenceExpiry.Value,
                DateTimeKind.Local => dto.LicenceExpiry.Value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(dto.LicenceExpiry.Value, DateTimeKind.Utc)
            }
            : null;

        return new User
        {
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            RoleId = dto.RoleId,
            PasswordHash = passwordHash,
            LicenceNumber = string.IsNullOrWhiteSpace(dto.LicenceNumber) ? null : dto.LicenceNumber.Trim(),
            LicenceExpiry = licenceExpiryUtc,
            IsActive = true,
            MustChangePassword = true
        };
    }

    public static UserResponseDto ToResponseDto(User user, string? roleName = null)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            RoleId = user.RoleId,
            RoleName = roleName ?? user.Role?.Name ?? string.Empty,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            PhotoUrl = user.PhotoUrl,
            LicenceNumber = user.LicenceNumber,
            LicenceExpiry = user.LicenceExpiry,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword
        };
    }
}