using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Notes.DTOs;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Notes.Queries.GetNoteHistory;

public class GetNoteHistoryQueryHandler : IRequestHandler<GetNoteHistoryQuery, GetNoteHistoryResult>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IFollowUpNoteRepository _followUpNoteRepository;

    public GetNoteHistoryQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        IFollowUpNoteRepository followUpNoteRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _followUpNoteRepository = followUpNoteRepository;
    }

    public async Task<GetNoteHistoryResult> Handle(GetNoteHistoryQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);
        await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);

        var notes = await _followUpNoteRepository.GetAllByMemberAsync(request.MemberId, cancellationToken);

        return new GetNoteHistoryResult
        {
            Items = notes.Select(note => note.ToDto()).ToArray(),
            TotalCount = notes.Count
        };
    }
}
