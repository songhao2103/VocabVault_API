using Microsoft.EntityFrameworkCore;
using VocabVault.Domain.Aggregates.Auth;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Infrastructure.Persistence.Repositories;

public class RefreshTokenRepository : BaseRepository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(ApplicationDbContext context) : base(context)
    {
    }

    public Task<RefreshToken?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
        => _dbSet.SingleOrDefaultAsync(
            token => token.TokenHash == tokenHash,
            cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Where(token => token.UserId == userId &&
                            token.RevokedAt == null &&
                            token.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);
}
