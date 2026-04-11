using MediatR;
using ProMan.Application.Common.Models.Reports;

namespace ProMan.Application.Features.Reports.Queries.GetReport;

public class GetReportQuery : IRequest<ReportResponseDto>
{
    public Guid ProjectId { get; set; }
    public Guid ReportId { get; set; }
}
