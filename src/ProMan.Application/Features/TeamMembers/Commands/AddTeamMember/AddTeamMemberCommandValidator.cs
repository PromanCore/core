using FluentValidation;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;

public class AddTeamMemberCommandValidator : AbstractValidator<AddTeamMemberCommand>
{
    public AddTeamMemberCommandValidator()
    {
        RuleFor(command => command.Name)
            .Custom((name, context) =>
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    context.AddFailure(nameof(AddTeamMemberCommand.Name), "Member name is required");
                    return;
                }

                var trimmedName = name.Trim();
                if (trimmedName.Length is < 2 or > 100)
                    context.AddFailure(nameof(AddTeamMemberCommand.Name), "Member name must be between 2 and 100 characters");
            });

        RuleFor(command => command.Role)
            .Must(role => role is null || role.Trim().Length <= 100)
            .WithMessage("Role must not exceed 100 characters");

        RuleFor(command => command.ExperienceLevel)
            .Must(experienceLevel => TeamMembersContractMapper.TryParseExperienceLevel(experienceLevel, out _))
            .When(command => !string.IsNullOrWhiteSpace(command.ExperienceLevel))
            .WithMessage(TeamMembersContractMapper.InvalidExperienceLevelMessage);

        RuleFor(command => command.Skills)
            .Custom((skills, context) => ValidateSkills(skills, context));
    }

    internal static void ValidateSkills<T>(List<TeamMemberSkillInput>? skills, ValidationContext<T> context)
        where T : notnull
    {
        if (skills is null || skills.Count == 0)
        {
            context.AddFailure("skills", "At least one skill is required");
            return;
        }

        var seenSkills = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < skills.Count; index++)
        {
            var skill = skills[index];
            var skillFieldPrefix = $"skills[{index}]";

            if (string.IsNullOrWhiteSpace(skill.SkillName))
            {
                context.AddFailure($"{skillFieldPrefix}.skillName", "Each skill must have a skill name");
            }
            else
            {
                var normalizedSkillName = skill.SkillName.Trim();
                if (normalizedSkillName.Length > 100)
                    context.AddFailure($"{skillFieldPrefix}.skillName", "Skill name must not exceed 100 characters");

                if (!seenSkills.Add(normalizedSkillName))
                    context.AddFailure("skills", $"Duplicate skill name: '{normalizedSkillName}'");
            }

            if (!TeamMembersContractMapper.TryParseProficiencyLevel(skill.ProficiencyLevel, out _))
            {
                context.AddFailure(
                    $"{skillFieldPrefix}.proficiencyLevel",
                    TeamMembersContractMapper.InvalidProficiencyLevelMessage);
            }
        }
    }
}
