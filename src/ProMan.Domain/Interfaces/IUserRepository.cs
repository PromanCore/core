using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsWithEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsWithEmailExcludingUserAsync(string email, Guid excludedUserId, CancellationToken cancellationToken = default);
}
