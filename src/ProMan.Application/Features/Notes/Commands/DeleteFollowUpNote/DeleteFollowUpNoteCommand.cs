using MediatR;
using ProMan.Application.Features.Notes.DTOs;

namespace ProMan.Application.Features.Notes.Commands.DeleteFollowUpNote;

public class DeleteFollowUpNoteCommand : IRequest<NoteActionMessageDto>
{
    public Guid ProjectId { get; set; }
    public Guid MemberId { get; set; }
    public Guid NoteId { get; set; }
}
