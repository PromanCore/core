using System.Linq.Expressions;
using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface ITeamMemberRepository : IRepository<TeamMember>
{
    Task<IReadOnlyList<TProjection>> GetProjectedByProjectAsync<TProjection>(
        Guid projectId,
        Expression<Func<TeamMember, TProjection>> selector,
        CancellationToken cancellationToken = default);
    Task<TProjection?> GetProjectedByIdWithProjectCheckAsync<TProjection>(
        Guid memberId,
        Guid projectId,
        Expression<Func<TeamMember, TProjection>> selector,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamMember>> GetAllByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<TeamMember?> GetByIdWithProjectCheckAsync(Guid memberId, Guid projectId, CancellationToken cancellationToken = default);
}
