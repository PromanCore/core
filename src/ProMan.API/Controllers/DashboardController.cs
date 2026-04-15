using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Dashboard.DTOs;
using ProMan.Application.Features.Dashboard.Queries.GetDashboard;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects")]
public class DashboardController : BaseApiController
{
    private static readonly JsonSerializerOptions DashboardJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    [HttpGet("{projectId:guid}/dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DashboardDto>>> GetDashboard([FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new GetDashboardQuery
        {
            ProjectId = projectId
        });

        return new JsonResult(ApiResponse<DashboardDto>.Success(result), DashboardJsonOptions);
    }
}
