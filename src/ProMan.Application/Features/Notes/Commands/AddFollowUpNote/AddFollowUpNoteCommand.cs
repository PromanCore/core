using System.Text.Json.Serialization;
using MediatR;
using ProMan.Application.Features.Notes.DTOs;

namespace ProMan.Application.Features.Notes.Commands.AddFollowUpNote;

public class AddFollowUpNoteCommand : IRequest<FollowUpNoteDto>
{
    [JsonIgnore]
    public Guid ProjectId { get; set; }

    [JsonIgnore]
    public Guid MemberId { get; set; }

    public string? Title { get; set; }
    public string? Content { get; set; }
}
