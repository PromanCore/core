using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Common.Models.Reports;
using ProMan.Application.Features.Reports.Commands.DeleteReport;
using ProMan.Application.Features.Reports.Commands.GenerateReport;
using ProMan.Application.Features.Reports.Queries.ExportReportAsPdf;
using ProMan.Application.Features.Reports.Queries.GetReport;
using ProMan.Application.Features.Reports.Queries.GetReportHistory;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects")]
public class ReportsController : BaseApiController
{
    [HttpPost("{projectId:guid}/reports")]
    [ProducesResponseType(typeof(ApiResponse<ReportResponseDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ReportResponseDto>>> GenerateReport(
        [FromRoute] Guid projectId,
        [FromBody] GenerateReportCommand command)
    {
        command.ProjectId = projectId;
        var result = await Mediator.Send(command);
        return CreatedResponse(result);
    }

    [HttpGet("{projectId:guid}/reports/{reportId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ReportResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ReportResponseDto>>> GetReport(
        [FromRoute] Guid projectId,
        [FromRoute] Guid reportId)
    {
        var result = await Mediator.Send(new GetReportQuery
        {
            ProjectId = projectId,
            ReportId = reportId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/reports/{reportId:guid}/export/pdf")]
    [Produces("application/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportReportAsPdf(
        [FromRoute] Guid projectId,
        [FromRoute] Guid reportId)
    {
        var result = await Mediator.Send(new ExportReportAsPdfQuery
        {
            ProjectId = projectId,
            ReportId = reportId
        });

        return File(result.Content, result.ContentType, result.FileName);
    }

    [HttpGet("{projectId:guid}/reports")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ReportHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ReportHistoryItemDto>>>> GetReportHistory(
        [FromRoute] Guid projectId,
        [FromQuery] string? reportType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await Mediator.Send(new GetReportHistoryQuery
        {
            ProjectId = projectId,
            ReportType = reportType,
            Page = page,
            PageSize = pageSize
        });

        return OkPagedResponse(result.Items, result.TotalCount, result.Page, result.PageSize);
    }

    [HttpDelete("{projectId:guid}/reports/{reportId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<DeleteReportResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DeleteReportResultDto>>> DeleteReport(
        [FromRoute] Guid projectId,
        [FromRoute] Guid reportId)
    {
        var result = await Mediator.Send(new DeleteReportCommand
        {
            ProjectId = projectId,
            ReportId = reportId
        });

        return OkResponse(result);
    }
}
