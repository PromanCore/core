using ProMan.Application.Common.Exceptions;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamMembers.Services;

public class TeamMemberAuthorizationService : ITeamMemberAuthorizationService
{
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IFollowUpNoteRepository _followUpNoteRepository;

    public TeamMemberAuthorizationService(
        ITeamMemberRepository teamMemberRepository,
        IFollowUpNoteRepository followUpNoteRepository)
    {
        _teamMemberRepository = teamMemberRepository;
        _followUpNoteRepository = followUpNoteRepository;
    }

    public async Task<TeamMember> ValidateMemberBelongsToProjectAsync(
        Guid projectId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var member = await _teamMemberRepository.GetByIdWithProjectCheckAsync(memberId, projectId, cancellationToken);
        if (member is null)
            throw new NotFoundException("Team member not found in this project");

        return member;
    }

    public async Task<FollowUpNote> ValidateNoteBelongsToMemberAsync(
        Guid memberId,
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        var note = await _followUpNoteRepository.GetByIdAsync(noteId, cancellationToken);
        if (note is null || note.MemberId != memberId)
            throw new NotFoundException("Note not found");

        return note;
    }
}
