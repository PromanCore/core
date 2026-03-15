using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamMembers.Commands.RemoveTeamMember;

public class RemoveTeamMemberCommandHandler : IRequestHandler<RemoveTeamMemberCommand, TeamMemberActionMessageDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IProjectRepository _projectRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IReportRepository _reportRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveTeamMemberCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        IProjectRepository projectRepository,
        ITeamMemberRepository teamMemberRepository,
        IReportRepository reportRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _projectRepository = projectRepository;
        _teamMemberRepository = teamMemberRepository;
        _reportRepository = reportRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<TeamMemberActionMessageDto> Handle(RemoveTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);
        if (project.Status == ProjectStatus.Archived || project.ArchivedAt.HasValue)
            throw new BadRequestException("Cannot remove members from an archived project");

        var member = await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);

        // Keep all tracked changes in a single SaveChanges call so EF Core can use
        // its provider-specific transaction handling without conflicting with SQL
        // Server retry execution strategies.
        await _reportRepository.ClearMemberReferenceAsync(member.Id, cancellationToken);

        _teamMemberRepository.Delete(member);
        project.TeamMemberCount = Math.Max(0, project.TeamMemberCount - 1);
        _projectRepository.Update(project);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.TeamMemberRemoved,
            $"Team member '{member.Name}' was removed.",
            userId,
            new
            {
                memberId = member.Id,
                memberName = member.Name,
                role = member.Role
            });

        return new TeamMemberActionMessageDto
        {
            Message = "Team member removed successfully"
        };
    }
}
