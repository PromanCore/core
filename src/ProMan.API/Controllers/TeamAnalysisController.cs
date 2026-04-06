using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.TeamAnalysis.Commands.RequestIndividualAnalysis;
using ProMan.Application.Features.TeamAnalysis.Commands.RequestTeamAnalysis;
using ProMan.Application.Features.TeamAnalysis.DTOs;
using ProMan.Application.Features.TeamAnalysis.Queries.GetAnalysisHistory;
using ProMan.Application.Features.TeamAnalysis.Queries.GetIndividualAnalysisResult;
using ProMan.Application.Features.TeamAnalysis.Queries.GetTeamAnalysisResult;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects")]
public class TeamAnalysisController : BaseApiController
{
    [HttpPost("{projectId:guid}/members/{memberId:guid}/analyze")]
    [ProducesResponseType(typeof(ApiResponse<IndividualAnalysisResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IndividualAnalysisResponse>>> RequestIndividualAnalysis(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId)
    {
        var result = await Mediator.Send(new RequestIndividualAnalysisCommand
        {
            ProjectId = projectId,
            MemberId = memberId
        });

        return OkResponse(result);
    }

    [HttpPost("{projectId:guid}/team/analyze")]
    [ProducesResponseType(typeof(ApiResponse<TeamAnalysisResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TeamAnalysisResponse>>> RequestTeamAnalysis([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new RequestTeamAnalysisCommand
        {
            ProjectId = projectId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/team/analyses")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AnalysisHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AnalysisHistoryItemDto>>>> GetAnalysisHistory(
        [FromRoute] Guid projectId,
        [FromQuery] string? analysisType,
        [FromQuery] Guid? memberId)
    {
        var result = await Mediator.Send(new GetAnalysisHistoryQuery
        {
            ProjectId = projectId,
            AnalysisType = analysisType,
            MemberId = memberId
        });

        return OkResponse<IReadOnlyList<AnalysisHistoryItemDto>>(result.Items, new Dictionary<string, object>
        {
            ["totalCount"] = result.TotalCount
        });
    }

    [HttpGet("{projectId:guid}/members/{memberId:guid}/analysis/analyses")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AnalysisHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AnalysisHistoryItemDto>>>> GetIndividualAnalysisHistory(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId)
    {
        var result = await Mediator.Send(new GetAnalysisHistoryQuery
        {
            ProjectId = projectId,
            AnalysisType = "Individual",
            MemberId = memberId
        });

        return OkResponse<IReadOnlyList<AnalysisHistoryItemDto>>(result.Items, new Dictionary<string, object>
        {
            ["totalCount"] = result.TotalCount
        });
    }

    [HttpGet("{projectId:guid}/team/analyses/{analysisId}")]
    [ProducesResponseType(typeof(ApiResponse<TeamAnalysisResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TeamAnalysisResponse>>> GetTeamAnalysisResult(
        [FromRoute] Guid projectId,
        [FromRoute] string analysisId)
    {
        var result = await Mediator.Send(new GetTeamAnalysisResultQuery
        {
            ProjectId = projectId,
            AnalysisId = analysisId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/team/results")]
    [ProducesResponseType(typeof(ApiResponse<TeamAnalysisResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TeamAnalysisResponse>>> GetLatestTeamAnalysisResult(
        [FromRoute] Guid projectId,
        [FromQuery] string? analysisId)
    {
        var result = await Mediator.Send(new GetTeamAnalysisResultQuery
        {
            ProjectId = projectId,
            AnalysisId = analysisId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/members/{memberId:guid}/analysis/results")]
    [ProducesResponseType(typeof(ApiResponse<IndividualAnalysisResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IndividualAnalysisResponse>>> GetIndividualAnalysisResult(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId,
        [FromQuery] string? analysisId)
    {
        var result = await Mediator.Send(new GetIndividualAnalysisResultQuery
        {
            ProjectId = projectId,
            MemberId = memberId,
            AnalysisId = analysisId
        });

        return OkResponse(result);
    }
}
