using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class TeamMemberRepository : GenericRepository<TeamMember>, ITeamMemberRepository
{
    public TeamMemberRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<TProjection>> GetProjectedByProjectAsync<TProjection>(
        Guid projectId,
        Expression<Func<TeamMember, TProjection>> selector,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(tm => tm.ProjectId == projectId)
            .OrderBy(tm => tm.Name)
            .Select(selector)
            .ToListAsync(cancellationToken);
    }

    public async Task<TProjection?> GetProjectedByIdWithProjectCheckAsync<TProjection>(
        Guid memberId,
        Guid projectId,
        Expression<Func<TeamMember, TProjection>> selector,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(tm => tm.Id == memberId && tm.ProjectId == projectId)
            .Select(selector)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TeamMember>> GetAllByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(tm => tm.ProjectId == projectId)
            .Include(tm => tm.Skills)
            .OrderBy(tm => tm.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<TeamMember?> GetByIdWithProjectCheckAsync(Guid memberId, Guid projectId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(tm => tm.Skills)
            .Include(tm => tm.FollowUpNotes)
            .Include(tm => tm.AnalysisResults)
            .AsSplitQuery()
            .FirstOrDefaultAsync(tm => tm.Id == memberId && tm.ProjectId == projectId, cancellationToken);
    }
}
