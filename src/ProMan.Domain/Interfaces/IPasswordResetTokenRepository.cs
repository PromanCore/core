using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface IPasswordResetTokenRepository : IRepository<PasswordResetToken>
{
    Task<PasswordResetToken?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task InvalidateAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> HasRecentRequestForEmailAsync(string email, int withinSeconds, CancellationToken cancellationToken = default);
}
