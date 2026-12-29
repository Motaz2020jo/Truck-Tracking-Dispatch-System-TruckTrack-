using TruckTrack.Core.DTOs.Users;

namespace TruckTrack.Core.Service;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(CreateUserDto dto, CancellationToken cancellationToken = default);
    Task<UserProfileResponseDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserProfileResponseDto> UpdateProfileAsync(int userId, UpdateProfileRequestDto dto, CancellationToken cancellationToken = default);
    Task<UserProfileResponseDto> UpdateProfilePhotoAsync(
        int userId,
        Stream fileStream,
        string fileName,
        string contentType,
        string webRootPath,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserResponseDto>> GetUsersAsync(
        string? search = null,
        string? role = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    Task<UserResponseDto> ChangeUserRoleAsync(
        int targetUserId,
        int roleId,
        int adminUserId,
        CancellationToken cancellationToken = default);

    Task<UserResponseDto> SetUserActiveStatusAsync(
        int targetUserId,
        bool isActive,
        int adminUserId,
        CancellationToken cancellationToken = default);
}