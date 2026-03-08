using FluentValidation;

namespace ProMan.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommandValidator : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectCommandValidator()
    {
        RuleFor(command => command.UpdateProject)
            .Equal(true)
            .WithMessage("At least one field must be provided for update");

        RuleFor(command => command.ProjectName)
            .Custom((projectName, context) =>
            {
                var command = context.InstanceToValidate;
                if (!command.HasProjectName)
                    return;

                if (string.IsNullOrWhiteSpace(projectName))
                {
                    context.AddFailure(nameof(UpdateProjectCommand.ProjectName), "Project name is required");
                    return;
                }

                if (projectName.Trim().Length > 200)
                    context.AddFailure(nameof(UpdateProjectCommand.ProjectName), "Project name must not exceed 200 characters");
            });

        RuleFor(command => command.Description)
            .MaximumLength(2000)
            .When(command => command.HasDescription && command.Description is not null)
            .WithMessage("Description must not exceed 2000 characters");

        RuleFor(command => command.ProjectType)
            .Must(projectType => ProjectContractMapper.TryParseProjectType(projectType, out _))
            .When(command => command.HasProjectType && !string.IsNullOrWhiteSpace(command.ProjectType))
            .WithMessage(ProjectContractMapper.InvalidProjectTypeMessage);

        RuleFor(command => command.IndustryDomain)
            .MaximumLength(100)
            .When(command => command.HasIndustryDomain && command.IndustryDomain is not null)
            .WithMessage("Industry domain must not exceed 100 characters");

        RuleFor(command => command.StartDate)
            .Must(startDate => ProjectContractMapper.TryParseDate(startDate, out _))
            .When(command => command.HasStartDate && command.StartDate is not null)
            .WithMessage(ProjectContractMapper.InvalidDateMessage);

        RuleFor(command => command.ExpectedEndDate)
            .Must(expectedEndDate => ProjectContractMapper.TryParseDate(expectedEndDate, out _))
            .When(command => command.HasExpectedEndDate && command.ExpectedEndDate is not null)
            .WithMessage(ProjectContractMapper.InvalidDateMessage);

        RuleFor(command => command.Status)
            .Must(status => string.IsNullOrWhiteSpace(status) || ProjectContractMapper.TryParseProjectStatus(status, out _))
            .When(command => command.HasStatus)
            .WithMessage(ProjectContractMapper.InvalidUpdateStatusMessage);

        RuleFor(command => command)
            .Custom((command, context) =>
            {
                if (!ProjectContractMapper.TryParseDate(command.HasStartDate ? command.StartDate : null, out var startDate)
                    || !ProjectContractMapper.TryParseDate(command.HasExpectedEndDate ? command.ExpectedEndDate : null,
                        out var expectedEndDate))
                    return;

                if (startDate.HasValue && expectedEndDate.HasValue && startDate.Value >= expectedEndDate.Value)
                    context.AddFailure(nameof(UpdateProjectCommand.StartDate), "Start date must be before expected end date");
            });
    }
}
