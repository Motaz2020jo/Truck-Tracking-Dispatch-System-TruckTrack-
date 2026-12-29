using FluentValidation;
using TruckTrack.Core.DTOs.Users;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Security;
using TruckTrack.Core.Service;

namespace TruckTrack.Infra.Service;

public class UserService : IUserService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] AllowedContentTypes =
    [
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp"
    ];

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IValidator<CreateUserDto> _createUserValidator;

    public UserService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IValidator<CreateUserDto> createUserValidator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _createUserValidator = createUserValidator;
    }

    public async Task<UserResponseDto> CreateUserAsync(CreateUserDto dto, CancellationToken cancellationToken = default)
    {
        await _createUserValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var emailExists = await _userRepository.EmailExistsAsync(dto.Email, cancellationToken);
        if (emailExists)
        {
            throw new ConflictException("A user with this email already exists.");
        }

        var role = await _userRepository.GetRoleByIdAsync(dto.RoleId, cancellationToken);
        if (role is null)
        {
            throw new NotFoundException($"Role with ID {dto.RoleId} was not found.");
        }

        var passwordHash = _passwordHasher.HashPassword(dto.TemporaryPassword);
        var user = UserMapper.ToEntity(dto, passwordHash);

        if (user.LicenceExpiry.HasValue)
        {
            user.LicenceExpiry = EnsureUtc(user.LicenceExpiry.Value);
        }

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return UserMapper.ToResponseDto(user, role.Name);
    }

    public async Task<UserProfileResponseDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRoleAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"User with ID {userId} was not found.");
        }

        return MapToProfileDto(user);
    }

    public async Task<UserProfileResponseDto> UpdateProfileAsync(
        int userId,
        UpdateProfileRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.PhoneNumber))
        {
            throw new BadRequestException("Full name and phone number are required.");
        }

        var user = await _userRepository.GetByIdWithRoleAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"User with ID {userId} was not found.");
        }

        user.FullName = dto.FullName.Trim();
        user.PhoneNumber = dto.PhoneNumber.Trim();

        var isDriver = string.Equals(user.Role?.Name, "Driver", StringComparison.OrdinalIgnoreCase);
        if (isDriver)
        {
            user.LicenceNumber = string.IsNullOrWhiteSpace(dto.LicenceNumber) ? null : dto.LicenceNumber.Trim();
            user.LicenceExpiry = dto.LicenceExpiry.HasValue ? EnsureUtc(dto.LicenceExpiry.Value) : null;
        }

        await _userRepository.SaveChangesAsync(cancellationToken);
        return MapToProfileDto(user);
    }

    public async Task<UserProfileResponseDto> UpdateProfilePhotoAsync(
        int userId,
        Stream fileStream,
        string fileName,
        string contentType,
        string webRootPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fileStream);

        if (fileStream.Length == 0)
        {
            throw new BadRequestException("Uploaded file is empty.");
        }

        const long maxFileSize = 5 * 1024 * 1024; // 5 MB
        if (fileStream.Length > maxFileSize)
        {
            throw new BadRequestException("Photo size must not exceed 5 MB.");
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new BadRequestException("Only JPG, JPEG, PNG, and WEBP images are allowed.");
        }

        if (!string.IsNullOrWhiteSpace(contentType) &&
            !AllowedContentTypes.Contains(contentType.ToLowerInvariant()))
        {
            throw new BadRequestException("Invalid image content type.");
        }

        var user = await _userRepository.GetByIdWithRoleAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"User with ID {userId} was not found.");
        }

        var rootPath = ResolveWebRootPath(webRootPath);
        var uploadsFolder = Path.Combine(rootPath, "uploads", "profiles");
        Directory.CreateDirectory(uploadsFolder);

        var uniqueFileName = $"{user.Id}_{Guid.NewGuid():N}{extension}";
        var fullFilePath = Path.Combine(uploadsFolder, uniqueFileName);

        if (fileStream.CanSeek)
        {
            fileStream.Position = 0;
        }

        await using var outputStream = new FileStream(fullFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await fileStream.CopyToAsync(outputStream, cancellationToken);

        user.PhotoUrl = $"/uploads/profiles/{uniqueFileName}";
        await _userRepository.SaveChangesAsync(cancellationToken);

        return MapToProfileDto(user);
    }

    // FR-06: Admin lists and searches users
    public async Task<IReadOnlyList<UserResponseDto>> GetUsersAsync(
        string? search = null,
        string? role = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllWithRoleAsync(cancellationToken);

        var query = users.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                (!string.IsNullOrWhiteSpace(u.FullName) && u.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(u.Email) && u.Email.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(u.PhoneNumber) && u.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var targetRole = role.Trim();
            query = query.Where(u => string.Equals(u.Role?.Name, targetRole, StringComparison.OrdinalIgnoreCase));
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        return query
            .Select(u => UserMapper.ToResponseDto(u, u.Role?.Name ?? string.Empty))
            .ToList();
    }

    // FR-06: Admin changes user role
    public async Task<UserResponseDto> ChangeUserRoleAsync(
        int targetUserId,
        int roleId,
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (targetUserId == adminUserId)
        {
            throw new BadRequestException("Admin cannot change their own role.");
        }

        var user = await _userRepository.GetByIdWithRoleAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"User with ID {targetUserId} was not found.");
        }

        var role = await _userRepository.GetRoleByIdAsync(roleId, cancellationToken);
        if (role is null)
        {
            throw new NotFoundException($"Role with ID {roleId} was not found.");
        }

        user.RoleId = role.Id;
        user.Role = role;

        await _userRepository.SaveChangesAsync(cancellationToken);

        return UserMapper.ToResponseDto(user, role.Name);
    }

    // FR-06: Admin activates or deactivates a user account
    public async Task<UserResponseDto> SetUserActiveStatusAsync(
        int targetUserId,
        bool isActive,
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!isActive && targetUserId == adminUserId)
        {
            throw new BadRequestException("Admin cannot deactivate their own account.");
        }

        var user = await _userRepository.GetByIdWithRoleAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"User with ID {targetUserId} was not found.");
        }

        user.IsActive = isActive;
        await _userRepository.SaveChangesAsync(cancellationToken);

        return UserMapper.ToResponseDto(user, user.Role?.Name ?? string.Empty);
    }

    private static DateTime EnsureUtc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private static string ResolveWebRootPath(string webRootPath)
    {
        if (!string.IsNullOrWhiteSpace(webRootPath))
        {
            return webRootPath;
        }

        var apiWwwRoot = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "TruckTrack.Api", "wwwroot"));

        if (Directory.Exists(Path.GetDirectoryName(apiWwwRoot)!))
        {
            return apiWwwRoot;
        }

        return Path.Combine(AppContext.BaseDirectory, "wwwroot");
    }

    private static UserProfileResponseDto MapToProfileDto(User user)
    {
        return new UserProfileResponseDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role?.Name ?? string.Empty,
            PhotoUrl = user.PhotoUrl,
            LicenceNumber = user.LicenceNumber,
            LicenceExpiry = user.LicenceExpiry
        };
    }
}