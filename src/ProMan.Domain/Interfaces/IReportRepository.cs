using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Interfaces;

public interface IReportRepository : IRepository<Report>
{
    Task ClearMemberReferenceAsync(Guid memberId, CancellationToken cancellationToken = default);
    Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<Report?> GetByIdWithProjectCheckAsync(Guid reportId, Guid projectId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Report> Items, int TotalCount)> GetPagedByProjectAsync(
        Guid projectId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Report> Items, int TotalCount)> GetPagedByProjectAsync(
        Guid projectId,
        ReportType? reportType,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
