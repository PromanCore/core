using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;

public class AddTeamMemberCommandHandler : IRequestHandler<AddTeamMemberCommand, TeamMemberDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IProjectRepository _projectRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public AddTeamMemberCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IProjectRepository projectRepository,
        ITeamMemberRepository teamMemberRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _projectRepository = projectRepository;
        _teamMemberRepository = teamMemberRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<TeamMemberDto> Handle(AddTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(
            request.ProjectId,
            userId,
            cancellationToken);

        TeamMembersContractMapper.TryParseExperienceLevel(request.ExperienceLevel, out var experienceLevel);

        var member = new TeamMember
        {
            ProjectId = request.ProjectId,
            Name = request.Name!.Trim(),
            Role = TeamMembersContractMapper.NormalizeOptionalString(request.Role),
            ExperienceLevel = experienceLevel,
            Skills = request.Skills!
                .Select(skill =>
                {
                    TeamMembersContractMapper.TryParseProficiencyLevel(skill.ProficiencyLevel, out var proficiencyLevel);
                    return new Skill
                    {
                        SkillName = skill.SkillName!.Trim(),
                        ProficiencyLevel = proficiencyLevel
                    };
                })
                .ToList()
        };

        project.TeamMemberCount += 1;

        await _teamMemberRepository.AddAsync(member, cancellationToken);
        _projectRepository.Update(project);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.TeamMemberAdded,
            $"Team member '{member.Name}' was added.",
            userId,
            new
            {
                memberId = member.Id,
                memberName = member.Name,
                role = member.Role,
                skillCount = member.Skills.Count
            });

        return member.ToDto();
    }
}
