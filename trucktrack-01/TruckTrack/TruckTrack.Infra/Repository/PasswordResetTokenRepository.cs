using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data; 

namespace TruckTrack.Infra.Repository;

public class PasswordResetTokenRepository : IPasswordResetTokenRepository
{
    private readonly AppDbContext _context;

    public PasswordResetTokenRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> HasRecentUnusedTokenAsync(
        int userId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
    {
        return await _context.PasswordResetTokens
            .AnyAsync(
                t => t.UserId == userId && t.UsedAtUtc == null && t.CreatedAtUtc >= sinceUtc,
                cancellationToken);
    }

    public async Task<List<PasswordResetToken>> GetUnusedByUserIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PasswordResetTokens
            .Where(t => t.UserId == userId && t.UsedAtUtc == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<PasswordResetToken?> GetByTokenHashWithUserAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        return await _context.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
    }

    public async Task AddAsync(PasswordResetToken token, CancellationToken cancellationToken = default)
    {
        await _context.PasswordResetTokens.AddAsync(token, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}