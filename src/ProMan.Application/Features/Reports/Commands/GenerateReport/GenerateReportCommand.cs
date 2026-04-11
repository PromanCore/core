using MediatR;
using ProMan.Application.Common.Models.Reports;

namespace ProMan.Application.Features.Reports.Commands.GenerateReport;

public class GenerateReportCommand : IRequest<ReportResponseDto>
{
    public Guid ProjectId { get; set; }
    public string? ReportType { get; set; }
    public Guid? MemberId { get; set; }
}
