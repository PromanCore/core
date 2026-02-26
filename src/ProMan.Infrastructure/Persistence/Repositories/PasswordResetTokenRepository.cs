using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class PasswordResetTokenRepository : GenericRepository<PasswordResetToken>, IPasswordResetTokenRepository
{
    public PasswordResetTokenRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PasswordResetToken?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(prt => prt.TokenHash == tokenHash && !prt.IsUsed, cancellationToken);
    }

    public async Task InvalidateAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tokens = await DbSet.Where(prt => prt.UserId == userId && !prt.IsUsed).ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.IsUsed = true;
        }
    }

    public async Task<bool> HasRecentRequestForEmailAsync(string email, int withinSeconds,
        CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-withinSeconds);

        return await DbSet
            .Include(token => token.User)
            .AnyAsync(
                token => token.User.Email == email.ToLower()
                         && token.CreatedAt >= cutoff,
                cancellationToken);
    }
}
