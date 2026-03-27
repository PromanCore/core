using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class AnalysisResultRepository : GenericRepository<AnalysisResult>, IAnalysisResultRepository
{
    public AnalysisResultRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<AnalysisResult?> GetLatestAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(ar => ar.ProjectId == projectId
                         && ar.AnalysisType == analysisType
                         && ar.MemberId == memberId)
            .OrderByDescending(ar => ar.Version)
            .ThenByDescending(ar => ar.UpdatedAt)
            .ThenByDescending(ar => ar.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<AnalysisResult?> GetLatestCompletedAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(ar => ar.ProjectId == projectId
                         && ar.AnalysisType == analysisType
                         && ar.Status == AnalysisStatus.Completed
                         && ar.MemberId == memberId)
            .OrderByDescending(ar => ar.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AnalysisResult>> GetHistoryByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(ar => ar.ProjectId == projectId)
            .OrderByDescending(ar => ar.Version)
            .ThenByDescending(ar => ar.UpdatedAt)
            .ThenByDescending(ar => ar.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AnalysisResult>> GetHistoryByProjectAsync(
        Guid projectId,
        IReadOnlyCollection<AnalysisType> analysisTypes,
        AnalysisType? analysisType = null,
        Guid? memberId = null,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(result => result.Member)
            .Where(result => result.ProjectId == projectId && analysisTypes.Contains(result.AnalysisType));

        if (analysisType.HasValue)
            query = query.Where(result => result.AnalysisType == analysisType.Value);

        if (memberId.HasValue)
            query = query.Where(result => result.MemberId == memberId.Value);

        return await query
            .OrderByDescending(result => result.Version)
            .ThenByDescending(result => result.UpdatedAt)
            .ThenByDescending(result => result.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<AnalysisResult?> GetInProgressAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(ar => ar.ProjectId == projectId
                                       && ar.AnalysisType == analysisType
                                       && ar.Status == AnalysisStatus.InProgress
                                       && ar.MemberId == memberId, cancellationToken);
    }

    public async Task<int> GetNextVersionAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null, CancellationToken cancellationToken = default)
    {
        var maxVersion = await DbSet
            .Where(ar => ar.ProjectId == projectId
                         && ar.AnalysisType == analysisType
                         && ar.MemberId == memberId)
            .MaxAsync(ar => (int?)ar.Version, cancellationToken);
        return (maxVersion ?? 0) + 1;
    }
}
