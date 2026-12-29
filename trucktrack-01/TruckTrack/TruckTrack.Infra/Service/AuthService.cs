using TruckTrack.Core.DTOs.Auth;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Security;
using TruckTrack.Core.Service;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Service;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IPasswordResetTokenRepository passwordResetTokenRepository,
        IEmailService emailService,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        var user = await _userRepository.GetByEmailWithRoleAsync(dto.Email, cancellationToken);
        if (user is null)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        var isPasswordValid = _passwordHasher.VerifyPassword(dto.Password, user.PasswordHash);
        if (!isPasswordValid)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("This account has been deactivated.");
        }

        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user);

        return new LoginResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.Name,
            MustChangePassword = user.MustChangePassword
        };
    }
    public async Task ChangePasswordAsync(int userId, ChangePasswordRequestDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.CurrentPassword) || string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            throw new BadRequestException("Current password and new password are required.");
        }

        if (dto.CurrentPassword == dto.NewPassword)
        {
            throw new BadRequestException("New password must be different from the current password.");
        }

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new UnauthorizedException("User not found.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("This account has been deactivated.");
        }

        var isCurrentValid = _passwordHasher.VerifyPassword(dto.CurrentPassword, user.PasswordHash);
        if (!isCurrentValid)
        {
            throw new UnauthorizedException("Current password is incorrect.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
        user.MustChangePassword = false;

        await _userRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequestDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Email))
        {
            return;
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailWithRoleAsync(email, cancellationToken);

        //Do not reveal whether the email exists or not to prevent user enumeration attacks
        if (user is null || !user.IsActive)
        {
            return;
        }

        var now = DateTime.UtcNow;

        // wait at least 60 seconds before allowing another password reset token to be generated for the same user
        var hasRecentToken = await _passwordResetTokenRepository
            .HasRecentUnusedTokenAsync(user.Id, now.AddSeconds(-60), cancellationToken);

        if (hasRecentToken)
        {
            return;
        }

        // Deactivate any previous unused reset links for the same user
        var oldTokens = await _passwordResetTokenRepository
            .GetUnusedByUserIdAsync(user.Id, cancellationToken);

        foreach (var oldToken in oldTokens)
        {
            oldToken.UsedAtUtc = now;
        }

        var rawToken = GenerateRawToken();
        var resetToken = new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = HashToken(rawToken),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(30)
        };

        await _passwordResetTokenRepository.AddAsync(resetToken, cancellationToken);
        await _passwordResetTokenRepository.SaveChangesAsync(cancellationToken);

        try
        {
            await _emailService.SendPasswordResetEmailAsync(
                user.Email,
                user.FullName,
                rawToken,
                resetToken.ExpiresAtUtc,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send password reset email for user {UserId}.", user.Id);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Token))
        {
            throw new BadRequestException("This password reset link is invalid or has expired.");
        }

        if (string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            throw new BadRequestException("New password is required.");
        }

        var tokenHash = HashToken(dto.Token);
        var now = DateTime.UtcNow;

        var tokenRecord = await _passwordResetTokenRepository
            .GetByTokenHashWithUserAsync(tokenHash, cancellationToken);

        if (tokenRecord is null ||
            tokenRecord.UsedAtUtc is not null ||
            tokenRecord.ExpiresAtUtc <= now ||
            tokenRecord.User is null ||
            !tokenRecord.User.IsActive)
        {
            throw new BadRequestException("This password reset link is invalid or has expired.");
        }

        if (_passwordHasher.VerifyPassword(dto.NewPassword, tokenRecord.User.PasswordHash))
        {
            throw new BadRequestException("New password must be different from the current password.");
        }

        tokenRecord.User.PasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
        tokenRecord.User.MustChangePassword = false;
        tokenRecord.UsedAtUtc = now;

        // Deactivate any other unused tokens for this user to prevent reuse
        var unusedTokens = await _passwordResetTokenRepository
            .GetUnusedByUserIdAsync(tokenRecord.UserId, cancellationToken);

        foreach (var other in unusedTokens)
        {
            if (other.Id != tokenRecord.Id)
            {
                other.UsedAtUtc = now;
            }
        }

        await _passwordResetTokenRepository.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken.Trim()));
        return Convert.ToHexString(bytes);
    }
}