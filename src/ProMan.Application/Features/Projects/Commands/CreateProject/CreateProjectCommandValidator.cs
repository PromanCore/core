using FluentValidation;

namespace ProMan.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        RuleFor(command => command.ProjectName)
            .Custom((projectName, context) =>
            {
                if (string.IsNullOrWhiteSpace(projectName))
                {
                    context.AddFailure(nameof(CreateProjectCommand.ProjectName), "Project name is required");
                    return;
                }

                if (projectName.Trim().Length > 200)
                    context.AddFailure(nameof(CreateProjectCommand.ProjectName), "Project name must not exceed 200 characters");
            });

        RuleFor(command => command.Description)
            .MaximumLength(2000)
            .When(command => command.Description is not null)
            .WithMessage("Description must not exceed 2000 characters");

        RuleFor(command => command.ProjectType)
            .Must(projectType => ProjectContractMapper.TryParseProjectType(projectType, out _))
            .When(command => !string.IsNullOrWhiteSpace(command.ProjectType))
            .WithMessage(ProjectContractMapper.InvalidProjectTypeMessage);

        RuleFor(command => command.IndustryDomain)
            .MaximumLength(100)
            .When(command => command.IndustryDomain is not null)
            .WithMessage("Industry domain must not exceed 100 characters");

        RuleFor(command => command.StartDate)
            .Must(startDate => ProjectContractMapper.TryParseDate(startDate, out _))
            .When(command => command.StartDate is not null)
            .WithMessage(ProjectContractMapper.InvalidDateMessage);

        RuleFor(command => command.ExpectedEndDate)
            .Must(expectedEndDate => ProjectContractMapper.TryParseDate(expectedEndDate, out _))
            .When(command => command.ExpectedEndDate is not null)
            .WithMessage(ProjectContractMapper.InvalidDateMessage);

        RuleFor(command => command)
            .Custom((command, context) =>
            {
                if (!ProjectContractMapper.TryParseDate(command.StartDate, out var startDate)
                    || !ProjectContractMapper.TryParseDate(command.ExpectedEndDate, out var expectedEndDate))
                    return;

                if (startDate.HasValue && expectedEndDate.HasValue && startDate.Value >= expectedEndDate.Value)
                {
                    context.AddFailure(nameof(CreateProjectCommand.StartDate), "Start date must be before expected end date");
                }
            });
    }
}
