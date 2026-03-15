using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamMembers.Commands.UpdateTeamMember;

public class UpdateTeamMemberCommandHandler : IRequestHandler<UpdateTeamMemberCommand, TeamMemberDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly ISkillRepository _skillRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTeamMemberCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        ITeamMemberRepository teamMemberRepository,
        ISkillRepository skillRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _teamMemberRepository = teamMemberRepository;
        _skillRepository = skillRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<TeamMemberDto> Handle(UpdateTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(request.ProjectId, userId, cancellationToken);
        var member = await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);
        var updatedFields = new List<string>();

        if (request.HasName)
        {
            member.Name = request.Name!.Trim();
            updatedFields.Add("name");
        }

        if (request.HasRole)
        {
            member.Role = TeamMembersContractMapper.NormalizeOptionalString(request.Role);
            updatedFields.Add("role");
        }

        if (request.HasExperienceLevel)
        {
            TeamMembersContractMapper.TryParseExperienceLevel(request.ExperienceLevel, out var experienceLevel);
            member.ExperienceLevel = experienceLevel;
            updatedFields.Add("experienceLevel");
        }

        var replacementSkills = request.HasSkills
            ? request.Skills!
                .Select(skill =>
                {
                    TeamMembersContractMapper.TryParseProficiencyLevel(skill.ProficiencyLevel, out var proficiencyLevel);
                    return new Skill
                    {
                        MemberId = member.Id,
                        SkillName = skill.SkillName!.Trim(),
                        ProficiencyLevel = proficiencyLevel
                    };
                })
                .ToList()
            : null;
        if (request.HasSkills)
            updatedFields.Add("skills");

        if (request.HasSkills)
        {
            // Keep skill replacement and member updates within a single SaveChanges call
            // so EF Core can use its provider-specific transaction handling without
            // conflicting with SQL Server retry execution strategies.
            await _skillRepository.ReplaceAllForMemberAsync(member.Id, replacementSkills!, cancellationToken);
            member.Skills = replacementSkills!;
        }

        _teamMemberRepository.Update(member);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var skills = request.HasSkills ? replacementSkills! : member.Skills;
        await _activityLogService.LogActivityAsync(
            request.ProjectId,
            ActivityType.TeamMemberUpdated,
            $"Team member '{member.Name}' was updated.",
            userId,
            new
            {
                memberId = member.Id,
                memberName = member.Name,
                updatedFields,
                role = member.Role,
                experienceLevel = TeamMembersContractMapper.ToContractValue(member.ExperienceLevel),
                skillCount = skills.Count
            });

        return member.ToDto(skills);
    }
}
