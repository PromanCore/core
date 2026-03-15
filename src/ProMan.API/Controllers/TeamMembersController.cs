using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;
using ProMan.Application.Features.TeamMembers.Commands.RemoveTeamMember;
using ProMan.Application.Features.TeamMembers.Commands.UpdateTeamMember;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Application.Features.TeamMembers.Queries.GetTeamMemberDetails;
using ProMan.Application.Features.TeamMembers.Queries.GetTeamMembers;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects/{projectId:guid}/members")]
public class TeamMembersController : BaseApiController
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TeamMemberDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<TeamMemberDto>>> AddTeamMember(
        [FromRoute] Guid projectId,
        [FromBody] AddTeamMemberCommand command)
    {
        command.ProjectId = projectId;
        var result = await Mediator.Send(command);
        return CreatedResponse(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TeamMemberSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TeamMemberSummaryDto>>>> GetTeamMembers(
        [FromRoute] Guid projectId)
    {
        var result = await Mediator.Send(new GetTeamMembersQuery { ProjectId = projectId });
        return OkResponse<IReadOnlyList<TeamMemberSummaryDto>>(result.Items, new Dictionary<string, object>
        {
            ["totalCount"] = result.TotalCount
        });
    }

    [HttpGet("{memberId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TeamMemberDetailsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TeamMemberDetailsDto>>> GetTeamMemberDetails(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId)
    {
        var result = await Mediator.Send(new GetTeamMemberDetailsQuery
        {
            ProjectId = projectId,
            MemberId = memberId
        });
        return OkResponse(result);
    }

    [HttpPut("{memberId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TeamMemberDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TeamMemberDto>>> UpdateTeamMember(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId,
        [FromBody] UpdateTeamMemberCommand command)
    {
        command.ProjectId = projectId;
        command.MemberId = memberId;
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [HttpDelete("{memberId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TeamMemberActionMessageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TeamMemberActionMessageDto>>> RemoveTeamMember(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId)
    {
        var result = await Mediator.Send(new RemoveTeamMemberCommand
        {
            ProjectId = projectId,
            MemberId = memberId
        });
        return OkResponse(result);
    }
}
