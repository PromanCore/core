using MediatR;
using ProMan.Application.Common.Models.Reports;

namespace ProMan.Application.Features.Reports.Commands.DeleteReport;

public class DeleteReportCommand : IRequest<DeleteReportResultDto>
{
    public Guid ProjectId { get; set; }
    public Guid ReportId { get; set; }
}
