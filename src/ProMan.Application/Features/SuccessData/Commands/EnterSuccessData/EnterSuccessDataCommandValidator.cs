using FluentValidation;
using ProMan.Application.Features.SuccessData.DTOs;

namespace ProMan.Application.Features.SuccessData.Commands.EnterSuccessData;

public class EnterSuccessDataCommandValidator : AbstractValidator<EnterSuccessDataCommand>
{
    public EnterSuccessDataCommandValidator()
    {
        RuleFor(command => command)
            .Custom((command, context) => ValidateCommand(
                command.PlanningIndicators,
                command.ExecutionReadiness,
                command.PerformanceMetrics,
                command.AdditionalContext,
                requirePlanningIndicators: true,
                updateMode: false,
                context));
    }

    internal static void ValidateCommand<TCommand>(
        SuccessPlanningIndicatorsInput? planningIndicators,
        SuccessExecutionReadinessInput? executionReadiness,
        SuccessPerformanceMetricsInput? performanceMetrics,
        string? additionalContext,
        bool requirePlanningIndicators,
        bool updateMode,
        ValidationContext<TCommand> context)
    {
        ValidateRequiredScaleField(
            context,
            "planningIndicators.projectGoalsClarity",
            planningIndicators?.ProjectGoalsClarity,
            planningIndicators?.HasProjectGoalsClarity ?? false,
            requirePlanningIndicators,
            SuccessDataContractMapper.ProjectGoalsClarityRequiredMessage,
            SuccessDataContractMapper.ProjectGoalsClarityRangeMessage);

        ValidateRequiredScaleField(
            context,
            "planningIndicators.requirementsStability",
            planningIndicators?.RequirementsStability,
            planningIndicators?.HasRequirementsStability ?? false,
            requirePlanningIndicators,
            SuccessDataContractMapper.RequirementsStabilityRequiredMessage,
            SuccessDataContractMapper.RequirementsStabilityRangeMessage);

        if ((planningIndicators?.HasStakeholderInvolvement == true || !updateMode)
            && !SuccessDataContractMapper.TryParseStakeholderInvolvement(planningIndicators?.StakeholderInvolvement, out _))
        {
            context.AddFailure(
                "planningIndicators.stakeholderInvolvement",
                SuccessDataContractMapper.InvalidStakeholderInvolvementMessage);
        }

        ValidateOptionalScaleField(
            context,
            "executionReadiness.teamCapabilityAlignment",
            executionReadiness?.TeamCapabilityAlignment,
            executionReadiness?.HasTeamCapabilityAlignment ?? false,
            SuccessDataContractMapper.TeamCapabilityAlignmentRangeMessage);

        ValidateOptionalScaleField(
            context,
            "executionReadiness.toolTechnologyReadiness",
            executionReadiness?.ToolTechnologyReadiness,
            executionReadiness?.HasToolTechnologyReadiness ?? false,
            SuccessDataContractMapper.ToolTechnologyReadinessRangeMessage);

        if ((executionReadiness?.HasRiskMitigationPlanning == true || !updateMode)
            && !SuccessDataContractMapper.TryParseRiskMitigationPlanning(executionReadiness?.RiskMitigationPlanning, out _))
        {
            context.AddFailure(
                "executionReadiness.riskMitigationPlanning",
                SuccessDataContractMapper.InvalidRiskMitigationPlanningMessage);
        }

        if ((performanceMetrics?.HasHistoricalPerformance == true || !updateMode)
            && !SuccessDataContractMapper.TryParseHistoricalPerformance(performanceMetrics?.HistoricalPerformance, out _))
        {
            context.AddFailure(
                "performanceMetrics.historicalPerformance",
                SuccessDataContractMapper.InvalidHistoricalPerformanceMessage);
        }

        ValidateOptionalScaleField(
            context,
            "performanceMetrics.qualityBenchmarks",
            performanceMetrics?.QualityBenchmarks,
            performanceMetrics?.HasQualityBenchmarks ?? false,
            SuccessDataContractMapper.QualityBenchmarksRangeMessage);

        if (performanceMetrics?.ExpectedKPIs is not null)
        {
            if (performanceMetrics.ExpectedKPIs.Count > 20)
            {
                context.AddFailure("performanceMetrics.expectedKPIs", SuccessDataContractMapper.MaxKpisMessage);
            }

            for (var i = 0; i < performanceMetrics.ExpectedKPIs.Count; i++)
            {
                var kpi = performanceMetrics.ExpectedKPIs[i];
                if (string.IsNullOrWhiteSpace(kpi.KpiName))
                {
                    context.AddFailure(
                        $"performanceMetrics.expectedKPIs[{i}].kpiName",
                        SuccessDataContractMapper.KpiNameRequiredMessage);
                    continue;
                }

                ValidateMaxLength(
                    context,
                    $"performanceMetrics.expectedKPIs[{i}].kpiName",
                    SuccessDataContractMapper.NormalizeOptionalString(kpi.KpiName),
                    200,
                    "KPI name must not exceed 200 characters");

                ValidateMaxLength(
                    context,
                    $"performanceMetrics.expectedKPIs[{i}].targetValue",
                    SuccessDataContractMapper.NormalizeOptionalString(kpi.TargetValue),
                    100,
                    "KPI target value must not exceed 100 characters");

                ValidateMaxLength(
                    context,
                    $"performanceMetrics.expectedKPIs[{i}].unit",
                    SuccessDataContractMapper.NormalizeOptionalString(kpi.Unit),
                    50,
                    "KPI unit must not exceed 50 characters");
            }
        }

        ValidateMaxLength(
            context,
            "additionalContext",
            SuccessDataContractMapper.NormalizeOptionalString(additionalContext),
            2000,
            "Additional context must not exceed 2000 characters");
    }

    private static void ValidateRequiredScaleField<TCommand>(
        ValidationContext<TCommand> context,
        string field,
        int? value,
        bool hasField,
        bool requireField,
        string requiredMessage,
        string rangeMessage)
    {
        if (requireField && !value.HasValue)
        {
            context.AddFailure(field, requiredMessage);
            return;
        }

        if (hasField && (!value.HasValue || value.Value is < 1 or > 10))
        {
            context.AddFailure(field, rangeMessage);
        }
    }

    private static void ValidateOptionalScaleField<TCommand>(
        ValidationContext<TCommand> context,
        string field,
        int? value,
        bool hasField,
        string rangeMessage)
    {
        if (hasField && value.HasValue && value.Value is < 1 or > 10)
            context.AddFailure(field, rangeMessage);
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
