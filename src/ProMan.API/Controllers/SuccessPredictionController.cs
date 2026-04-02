using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.SuccessPrediction.Commands.RequestSuccessPrediction;
using ProMan.Application.Features.SuccessPrediction.DTOs;
using ProMan.Application.Features.SuccessPrediction.Queries.GetSuccessPredictionHistory;
using ProMan.Application.Features.SuccessPrediction.Queries.GetSuccessPredictionResult;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects")]
public class SuccessPredictionController : BaseApiController
{
    [HttpPost("{projectId:guid}/success/predict")]
    [ProducesResponseType(typeof(ApiResponse<SuccessPredictionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SuccessPredictionResponse>>> RequestSuccessPrediction(
        [FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new RequestSuccessPredictionCommand
        {
            ProjectId = projectId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/success/results")]
    [ProducesResponseType(typeof(ApiResponse<SuccessPredictionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SuccessPredictionResponse>>> GetSuccessPredictionResult(
        [FromRoute] Guid projectId,
        [FromQuery] Guid? predictionId)
    {
        var result = await Mediator.Send(new GetSuccessPredictionResultQuery
        {
            ProjectId = projectId,
            PredictionId = predictionId
        });

        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/success/predictions")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SuccessPredictionHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SuccessPredictionHistoryItemDto>>>> GetSuccessPredictionHistory(
        [FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new GetSuccessPredictionHistoryQuery
        {
            ProjectId = projectId
        });

        return OkResponse<IReadOnlyList<SuccessPredictionHistoryItemDto>>(result.Items, new Dictionary<string, object>
        {
            ["totalCount"] = result.TotalCount
        });
    }
}
