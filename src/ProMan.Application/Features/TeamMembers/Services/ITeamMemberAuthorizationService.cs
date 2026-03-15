using ProMan.Domain.Entities;

namespace ProMan.Application.Features.TeamMembers.Services;

public interface ITeamMemberAuthorizationService
{
    Task<TeamMember> ValidateMemberBelongsToProjectAsync(
        Guid projectId,
        Guid memberId,
        CancellationToken cancellationToken = default);

    Task<FollowUpNote> ValidateNoteBelongsToMemberAsync(
        Guid memberId,
        Guid noteId,
        CancellationToken cancellationToken = default);
}
