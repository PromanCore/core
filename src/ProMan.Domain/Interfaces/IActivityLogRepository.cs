using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface IActivityLogRepository : IRepository<ActivityLog>
{
    Task<IReadOnlyList<ActivityLog>> GetRecentByProjectAsync(Guid projectId, int count, CancellationToken cancellationToken = default);
}
