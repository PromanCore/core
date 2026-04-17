using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class ActivityLogRepository : GenericRepository<ActivityLog>, IActivityLogRepository
{
    public ActivityLogRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ActivityLog>> GetRecentByProjectAsync(Guid projectId, int count, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(al => al.ProjectId == projectId)
            .OrderByDescending(al => al.Timestamp)
            .Take(count)
            .ToListAsync(cancellationToken);
    }
}
