using MediatR;
using ProMan.Application.Common.Models.Reports;

namespace ProMan.Application.Features.Reports.Queries.ExportReportAsPdf;

public class ExportReportAsPdfQuery : IRequest<PdfExportResultDto>
{
    public Guid ProjectId { get; set; }
    public Guid ReportId { get; set; }
}
