using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface IFailedLoginAttemptRepository : IRepository<FailedLoginAttempt>
{
    Task<int> GetRecentAttemptsCountAsync(Guid userId, int windowMinutes, CancellationToken cancellationToken = default);
    Task AddAttemptAsync(Guid userId, string? ipAddress, CancellationToken cancellationToken = default);
}
