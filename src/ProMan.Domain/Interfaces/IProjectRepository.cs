using System.Linq.Expressions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Interfaces;

public interface IProjectRepository : IRepository<Project>
{
    Task<(IReadOnlyList<TProjection> Items, int TotalCount)> GetPagedByOwnerAsync<TProjection>(
        Guid ownerId,
        ProjectStatus? statusFilter,
        string? search,
        int page,
        int pageSize,
        Expression<Func<Project, TProjection>> selector,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Project> Items, int TotalCount)> GetPagedByOwnerAsync(
        Guid ownerId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Project?> GetByIdWithOwnerCheckAsync(Guid projectId, Guid ownerId, CancellationToken cancellationToken = default);
}
