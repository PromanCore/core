using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class FailedLoginAttemptRepository : GenericRepository<FailedLoginAttempt>, IFailedLoginAttemptRepository
{
    public FailedLoginAttemptRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<int> GetRecentAttemptsCountAsync(Guid userId, int windowMinutes, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-windowMinutes);
        return await DbSet.CountAsync(f => f.UserId == userId && f.AttemptedAt >= cutoff, cancellationToken);
    }

    public async Task AddAttemptAsync(Guid userId, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var attempt = new FailedLoginAttempt
        {
            UserId = userId,
            AttemptedAt = DateTime.UtcNow,
            IpAddress = ipAddress
        };
        await DbSet.AddAsync(attempt, cancellationToken);
    }
}
