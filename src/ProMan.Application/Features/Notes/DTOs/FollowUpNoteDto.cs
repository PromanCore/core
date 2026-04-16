using ProMan.Domain.Entities;

namespace ProMan.Application.Features.Notes.DTOs;

public class FollowUpNoteDto
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class NoteActionMessageDto
{
    public string Message { get; set; } = string.Empty;
}

internal static class FollowUpNoteDtoMapper
{
    public static FollowUpNoteDto ToDto(this FollowUpNote note)
    {
        return new FollowUpNoteDto
        {
            Id = note.Id,
            Title = note.Title,
            Content = note.Content,
            CreatedAt = note.CreatedAt
        };
    }
}
