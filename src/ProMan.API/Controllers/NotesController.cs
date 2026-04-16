using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Notes.Commands.AddFollowUpNote;
using ProMan.Application.Features.Notes.Commands.DeleteFollowUpNote;
using ProMan.Application.Features.Notes.DTOs;
using ProMan.Application.Features.Notes.Queries.GetNoteHistory;

namespace ProMan.API.Controllers;

[Authorize]
[Route("api/projects/{projectId:guid}/members/{memberId:guid}/notes")]
public class NotesController : BaseApiController
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<FollowUpNoteDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<FollowUpNoteDto>>> AddFollowUpNote(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId,
        [FromBody] AddFollowUpNoteCommand command)
    {
        command.ProjectId = projectId;
        command.MemberId = memberId;
        var result = await Mediator.Send(command);
        return CreatedResponse(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FollowUpNoteDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FollowUpNoteDto>>>> GetNoteHistory(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId)
    {
        var result = await Mediator.Send(new GetNoteHistoryQuery
        {
            ProjectId = projectId,
            MemberId = memberId
        });

        return OkResponse<IReadOnlyList<FollowUpNoteDto>>(result.Items, new Dictionary<string, object>
        {
            ["totalCount"] = result.TotalCount
        });
    }

    [HttpDelete("{noteId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<NoteActionMessageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<NoteActionMessageDto>>> DeleteFollowUpNote(
        [FromRoute] Guid projectId,
        [FromRoute] Guid memberId,
        [FromRoute] Guid noteId)
    {
        var result = await Mediator.Send(new DeleteFollowUpNoteCommand
        {
            ProjectId = projectId,
            MemberId = memberId,
            NoteId = noteId
        });

        return OkResponse(result);
    }
}
