using MediatR;
using ProMan.Application.Common.Models.Reports;

namespace ProMan.Application.Features.Reports.Queries.GetReportHistory;

public class GetReportHistoryQuery : IRequest<ReportHistoryResultDto>
{
    public Guid ProjectId { get; set; }
    public string? ReportType { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
