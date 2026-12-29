using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repository;

public interface IPasswordResetTokenRepository
{
    Task<bool> HasRecentUnusedTokenAsync(int userId, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<List<PasswordResetToken>> GetUnusedByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<PasswordResetToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task AddAsync(PasswordResetToken token, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}