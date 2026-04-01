using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.RiskAnalysis.Commands.RequestRiskAnalysis;
using ProMan.Application.Features.RiskAnalysis.DTOs;
using ProMan.Application.Features.RiskAnalysis.Queries.GetRiskAnalysisHistory;
using ProMan.Application.Features.RiskAnalysis.Queries.GetRiskAnalysisResult;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects")]
public class RiskAnalysisController : BaseApiController
{
    [HttpPost("{projectId:guid}/risk/analyze")]
    [ProducesResponseType(typeof(ApiResponse<RiskAnalysisResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RiskAnalysisResponse>>> RequestRiskAnalysis([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new RequestRiskAnalysisCommand
        {
            ProjectId = projectId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/risk/results")]
    [ProducesResponseType(typeof(ApiResponse<RiskAnalysisResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RiskAnalysisResponse>>> GetRiskAnalysisResult(
        [FromRoute] Guid projectId,
        [FromQuery] Guid? analysisId)
    {
        var result = await Mediator.Send(new GetRiskAnalysisResultQuery
        {
            ProjectId = projectId,
            AnalysisId = analysisId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/risk/analyses")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RiskAnalysisHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RiskAnalysisHistoryItemDto>>>> GetRiskAnalysisHistory(
        [FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new GetRiskAnalysisHistoryQuery
        {
            ProjectId = projectId
        });

        return OkResponse<IReadOnlyList<RiskAnalysisHistoryItemDto>>(result.Items, new Dictionary<string, object>
        {
            ["totalCount"] = result.TotalCount
        });
    }
}
