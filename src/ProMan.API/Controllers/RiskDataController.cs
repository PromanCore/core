using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.RiskData.Commands.EnterRiskData;
using ProMan.Application.Features.RiskData.Commands.UpdateRiskData;
using ProMan.Application.Features.RiskData.DTOs;
using ProMan.Application.Features.RiskData.Queries.GetRiskInputData;

namespace ProMan.API.Controllers;

 [Authorize]
 [Route("api/projects")]
public class RiskDataController : BaseApiController
{
    [HttpPost("{projectId:guid}/risk/data")]
    [ProducesResponseType(typeof(ApiResponse<RiskInputDataDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<RiskInputDataDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RiskInputDataDto>>> EnterRiskData(
        [FromRoute] Guid projectId,
        [FromBody] EnterRiskDataCommand command)
    {
        command.ProjectId = projectId;

        var result = await Mediator.Send(command);
        if (result.ExistingDataFound)
        {
            return OkResponse(result.Data, new Dictionary<string, object>
            {
                ["existingDataFound"] = true
            });
        }

        return CreatedResponse(result.Data, new Dictionary<string, object>
        {
            ["preFillSuggestions"] = result.PreFillSuggestions ?? new RiskPreFillSuggestionsDto()
        });
    }

    [HttpPut("{projectId:guid}/risk/data")]
    [ProducesResponseType(typeof(ApiResponse<RiskInputDataDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RiskInputDataDto>>> UpdateRiskData(
        [FromRoute] Guid projectId,
        [FromBody] UpdateRiskDataCommand command)
    {
        command.ProjectId = projectId;
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [HttpGet("{projectId:guid}/risk/data")]
    [ProducesResponseType(typeof(ApiResponse<RiskInputDataDto?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RiskInputDataDto?>>> GetRiskInputData([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new GetRiskInputDataQuery
        {
            ProjectId = projectId
        });

        return OkResponse(result.Data, new Dictionary<string, object>
        {
            ["readyForAnalysis"] = result.ReadyForAnalysis
        });
    }
}
