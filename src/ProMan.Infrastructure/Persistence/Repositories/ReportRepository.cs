using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class ReportRepository : GenericRepository<Report>, IReportRepository
{
    public ReportRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task ClearMemberReferenceAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        var reports = await DbSet
            .Where(report => report.MemberId == memberId)
            .ToListAsync(cancellationToken);

        foreach (var report in reports)
            report.MemberId = null;
    }

    public async Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .CountAsync(report => report.ProjectId == projectId, cancellationToken);
    }

    public async Task<Report?> GetByIdWithProjectCheckAsync(
        Guid reportId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(report => report.Member)
            .FirstOrDefaultAsync(
                report => report.Id == reportId && report.ProjectId == projectId,
                cancellationToken);
    }

    public async Task<(IReadOnlyList<Report> Items, int TotalCount)> GetPagedByProjectAsync(
        Guid projectId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(report => report.Member)
            .Where(r => r.ProjectId == projectId)
            .OrderByDescending(r => r.GeneratedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Report> Items, int TotalCount)> GetPagedByProjectAsync(
        Guid projectId,
        ReportType? reportType,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(report => report.Member)
            .Where(report => report.ProjectId == projectId);

        if (reportType.HasValue)
            query = query.Where(report => report.ReportType == reportType.Value);

        var orderedQuery = query.OrderByDescending(report => report.GeneratedAt);
        var totalCount = await orderedQuery.CountAsync(cancellationToken);
        var items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
