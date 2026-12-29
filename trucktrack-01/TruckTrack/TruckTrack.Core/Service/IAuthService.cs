using TruckTrack.Core.DTOs.Auth;

namespace TruckTrack.Core.Service;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int userId, ChangePasswordRequestDto dto, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequestDto dto, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequestDto dto, CancellationToken cancellationToken = default);
}