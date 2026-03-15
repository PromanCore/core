using FluentValidation;
using ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Features.TeamMembers.Commands.UpdateTeamMember;

public class UpdateTeamMemberCommandValidator : AbstractValidator<UpdateTeamMemberCommand>
{
    public UpdateTeamMemberCommandValidator()
    {
        RuleFor(command => command.UpdateMember)
            .Equal(true)
            .WithMessage("At least one field must be provided for update");

        RuleFor(command => command.Name)
            .Custom((name, context) =>
            {
                var command = context.InstanceToValidate;
                if (!command.HasName)
                    return;

                if (string.IsNullOrWhiteSpace(name))
                {
                    context.AddFailure(nameof(UpdateTeamMemberCommand.Name), "Member name is required");
                    return;
                }

                var trimmedName = name.Trim();
                if (trimmedName.Length is < 2 or > 100)
                    context.AddFailure(nameof(UpdateTeamMemberCommand.Name), "Member name must be between 2 and 100 characters");
            });

        RuleFor(command => command.Role)
            .Must(role => role is null || role.Trim().Length <= 100)
            .When(command => command.HasRole)
            .WithMessage("Role must not exceed 100 characters");

        RuleFor(command => command.ExperienceLevel)
            .Must(experienceLevel => TeamMembersContractMapper.TryParseExperienceLevel(experienceLevel, out _))
            .When(command => command.HasExperienceLevel && !string.IsNullOrWhiteSpace(command.ExperienceLevel))
            .WithMessage(TeamMembersContractMapper.InvalidExperienceLevelMessage);

        RuleFor(command => command.Skills)
            .Custom((skills, context) =>
            {
                if (!context.InstanceToValidate.HasSkills)
                    return;

                AddTeamMemberCommandValidator.ValidateSkills(skills, context);
            });
    }
}
