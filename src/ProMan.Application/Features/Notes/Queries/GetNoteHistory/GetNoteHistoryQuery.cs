using MediatR;
using ProMan.Application.Features.Notes.DTOs;

namespace ProMan.Application.Features.Notes.Queries.GetNoteHistory;

public class GetNoteHistoryQuery : IRequest<GetNoteHistoryResult>
{
    public Guid ProjectId { get; set; }
    public Guid MemberId { get; set; }
}

public class GetNoteHistoryResult
{
    public IReadOnlyList<FollowUpNoteDto> Items { get; set; } = Array.Empty<FollowUpNoteDto>();
    public int TotalCount { get; set; }
}
