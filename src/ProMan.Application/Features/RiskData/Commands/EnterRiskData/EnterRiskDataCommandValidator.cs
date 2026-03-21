using FluentValidation;
using ProMan.Application.Features.RiskData.DTOs;

namespace ProMan.Application.Features.RiskData.Commands.EnterRiskData;

public class EnterRiskDataCommandValidator : AbstractValidator<EnterRiskDataCommand>
{
    public EnterRiskDataCommandValidator()
    {
        RuleFor(command => command)
            .Custom((command, context) => ValidateCommand(
                command.ProjectCharacteristics,
                command.ProjectConstraints,
                command.OperationalFactors,
                command.AdditionalContext,
                requireProjectSize: true,
                updateMode: false,
                context));
    }

    internal static void ValidateCommand<TCommand>(
        RiskProjectCharacteristicsInput? projectCharacteristics,
        RiskProjectConstraintsInput? projectConstraints,
        RiskOperationalFactorsInput? operationalFactors,
        string? additionalContext,
        bool requireProjectSize,
        bool updateMode,
        ValidationContext<TCommand> context)
    {
        if (requireProjectSize && string.IsNullOrWhiteSpace(projectCharacteristics?.ProjectSize))
        {
            context.AddFailure("projectCharacteristics.projectSize", RiskDataContractMapper.ProjectSizeRequiredMessage);
        }
        else if (!string.IsNullOrWhiteSpace(projectCharacteristics?.ProjectSize)
                 && !RiskDataContractMapper.TryParseProjectSize(projectCharacteristics.ProjectSize, out _))
        {
            context.AddFailure("projectCharacteristics.projectSize", RiskDataContractMapper.InvalidProjectSizeMessage);
        }

        if (!string.IsNullOrWhiteSpace(projectCharacteristics?.ProjectType)
            && !RiskDataContractMapper.TryParseProjectType(projectCharacteristics.ProjectType, out _))
        {
            context.AddFailure("projectCharacteristics.projectType", Projects.ProjectContractMapper.InvalidProjectTypeMessage);
        }

        ValidateMaxLength(
            context,
            "projectCharacteristics.industryDomain",
            RiskDataContractMapper.NormalizeOptionalString(projectCharacteristics?.IndustryDomain),
            100,
            "Industry domain must not exceed 100 characters");

        if (!string.IsNullOrWhiteSpace(projectConstraints?.BudgetRange)
            && !RiskDataContractMapper.TryParseBudgetRange(projectConstraints.BudgetRange, out _))
        {
            context.AddFailure("projectConstraints.budgetRange", RiskDataContractMapper.InvalidBudgetRangeMessage);
        }

        if (!string.IsNullOrWhiteSpace(projectConstraints?.TimelineDuration)
            && !RiskDataContractMapper.TryParseTimelineDuration(projectConstraints.TimelineDuration, out _))
        {
            context.AddFailure("projectConstraints.timelineDuration", RiskDataContractMapper.InvalidTimelineDurationMessage);
        }

        if (!string.IsNullOrWhiteSpace(projectConstraints?.ResourceAvailability)
            && !RiskDataContractMapper.TryParseResourceAvailability(projectConstraints.ResourceAvailability, out _))
        {
            context.AddFailure("projectConstraints.resourceAvailability", RiskDataContractMapper.InvalidResourceAvailabilityMessage);
        }

        if (!string.IsNullOrWhiteSpace(operationalFactors?.TeamExperienceLevel)
            && !RiskDataContractMapper.TryParseTeamExperienceLevel(operationalFactors.TeamExperienceLevel, out _))
        {
            context.AddFailure("operationalFactors.teamExperienceLevel", RiskDataContractMapper.InvalidTeamExperienceLevelMessage);
        }

        if (!string.IsNullOrWhiteSpace(operationalFactors?.TechnologyComplexity)
            && !RiskDataContractMapper.TryParseTechnologyComplexity(operationalFactors.TechnologyComplexity, out _))
        {
            context.AddFailure("operationalFactors.technologyComplexity", RiskDataContractMapper.InvalidTechnologyComplexityMessage);
        }

        if (operationalFactors?.ExternalDependencies?.HasCount == true || !updateMode)
        {
            var count = operationalFactors?.ExternalDependencies?.Count;
            if (count is < 0 or > 50)
            {
                context.AddFailure(
                    "operationalFactors.externalDependencies.count",
                    RiskDataContractMapper.InvalidExternalDependenciesCountMessage);
            }
        }

        ValidateMaxLength(
            context,
            "operationalFactors.externalDependencies.description",
            RiskDataContractMapper.NormalizeOptionalString(operationalFactors?.ExternalDependencies?.Description),
            1000,
            "External dependencies description must not exceed 1000 characters");

        ValidateMaxLength(
            context,
            "additionalContext",
            RiskDataContractMapper.NormalizeOptionalString(additionalContext),
            2000,
            "Additional context must not exceed 2000 characters");
    }

    private static void ValidateMaxLength<TCommand>(
        ValidationContext<TCommand> context,
        string field,
        string? value,
        int maxLength,
        string message)
    {
        if (value is not null && value.Length > maxLength)
            context.AddFailure(field, message);
    }
}
