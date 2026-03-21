using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.SuccessData.Commands.EnterSuccessData;
using ProMan.Application.Features.SuccessData.Commands.UpdateSuccessData;
using ProMan.Application.Features.SuccessData.DTOs;
using ProMan.Application.Features.SuccessData.Queries.GetSuccessInputData;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects")]
public class SuccessDataController : BaseApiController
{
    [HttpPost("{projectId:guid}/success/data")]
    [ProducesResponseType(typeof(ApiResponse<SuccessInputDataDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<SuccessInputDataDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SuccessInputDataDto>>> EnterSuccessData(
        [FromRoute] Guid projectId,
        [FromBody] EnterSuccessDataCommand command)
    {
        command.ProjectId = projectId;

        var result = await Mediator.Send(command);
        var meta = new Dictionary<string, object>
        {
            ["teamDataAvailable"] = result.TeamDataAvailable,
            ["riskAnalysisAvailable"] = result.RiskAnalysisAvailable
        };

        if (result.ExistingDataFound)
        {
            meta["existingDataFound"] = true;
            return OkResponse(result.Data, meta);
        }

        return CreatedResponse(result.Data, meta);
    }

    [HttpPut("{projectId:guid}/success/data")]
    [ProducesResponseType(typeof(ApiResponse<SuccessInputDataDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SuccessInputDataDto>>> UpdateSuccessData(
        [FromRoute] Guid projectId,
        [FromBody] UpdateSuccessDataCommand command)
    {
        command.ProjectId = projectId;
        var result = await Mediator.Send(command);

        return OkResponse(result.Data, new Dictionary<string, object>
        {
            ["teamDataAvailable"] = result.TeamDataAvailable,
            ["riskAnalysisAvailable"] = result.RiskAnalysisAvailable
        });
    }

    [HttpGet("{projectId:guid}/success/data")]
    [ProducesResponseType(typeof(ApiResponse<SuccessInputDataDto?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SuccessInputDataDto?>>> GetSuccessInputData([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new GetSuccessInputDataQuery
        {
            ProjectId = projectId
        });

        return OkResponse(result.Data, new Dictionary<string, object>
        {
            ["readyForPrediction"] = result.ReadyForPrediction,
            ["teamDataAvailable"] = result.TeamDataAvailable,
            ["riskAnalysisAvailable"] = result.RiskAnalysisAvailable
        });
    }
}
