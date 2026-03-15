using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamMembers.Queries.GetTeamMemberDetails;

public class GetTeamMemberDetailsQueryHandler : IRequestHandler<GetTeamMemberDetailsQuery, TeamMemberDetailsDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public GetTeamMemberDetailsQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        IAnalysisResultRepository analysisResultRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<TeamMemberDetailsDto> Handle(GetTeamMemberDetailsQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);
        var member = await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);

        var latestAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(
            request.ProjectId,
            AnalysisType.Individual,
            request.MemberId,
            cancellationToken);

        return member.ToDetailsDto(member.FollowUpNotes, latestAnalysis);
    }
}
