using ProMan.Domain.Entities;

namespace ProMan.Application.Features.SuccessData.DTOs;

public class SuccessInputDataDto
{
    public Guid Id { get; set; }
    public SuccessPlanningIndicatorsDto PlanningIndicators { get; set; } = new();
    public SuccessExecutionReadinessDto ExecutionReadiness { get; set; } = new();
    public SuccessPerformanceMetricsDto PerformanceMetrics { get; set; } = new();
    public string? AdditionalContext { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SuccessPlanningIndicatorsDto
{
    public int ProjectGoalsClarity { get; set; }
    public int RequirementsStability { get; set; }
    public string? StakeholderInvolvement { get; set; }
}

public class SuccessExecutionReadinessDto
{
    public int? TeamCapabilityAlignment { get; set; }
    public int? ToolTechnologyReadiness { get; set; }
    public string? RiskMitigationPlanning { get; set; }
}

public class SuccessPerformanceMetricsDto
{
    public string? HistoricalPerformance { get; set; }
    public IReadOnlyList<ExpectedKpiDto> ExpectedKPIs { get; set; } = [];
    public int? QualityBenchmarks { get; set; }
}

public class ExpectedKpiDto
{
    public string KpiName { get; set; } = string.Empty;
    public string? TargetValue { get; set; }
    public string? Unit { get; set; }
}

public class SuccessDataAvailabilityDto
{
    public bool TeamDataAvailable { get; set; }
    public bool RiskAnalysisAvailable { get; set; }
}

public class EnterSuccessDataResultDto
{
    public SuccessInputDataDto Data { get; set; } = new();
    public bool ExistingDataFound { get; set; }
    public bool TeamDataAvailable { get; set; }
    public bool RiskAnalysisAvailable { get; set; }
}

public class UpdateSuccessDataResultDto
{
    public SuccessInputDataDto Data { get; set; } = new();
    public bool TeamDataAvailable { get; set; }
    public bool RiskAnalysisAvailable { get; set; }
}

public class GetSuccessInputDataResultDto
{
    public SuccessInputDataDto? Data { get; set; }
    public bool ReadyForPrediction { get; set; }
    public bool TeamDataAvailable { get; set; }
    public bool RiskAnalysisAvailable { get; set; }
}

internal static class SuccessInputDataDtoMapper
{
    public static SuccessInputDataDto ToDto(this SuccessInputData successInputData)
    {
        return new SuccessInputDataDto
        {
            Id = successInputData.Id,
            PlanningIndicators = new SuccessPlanningIndicatorsDto
            {
                ProjectGoalsClarity = successInputData.ProjectGoalsClarity,
                RequirementsStability = successInputData.RequirementsStability,
                StakeholderInvolvement = SuccessDataContractMapper.ToContractValue(successInputData.StakeholderInvolvement)
            },
            ExecutionReadiness = new SuccessExecutionReadinessDto
            {
                TeamCapabilityAlignment = successInputData.TeamCapabilityAlignment,
                ToolTechnologyReadiness = successInputData.ToolTechnologyReadiness,
                RiskMitigationPlanning = SuccessDataContractMapper.ToContractValue(successInputData.RiskMitigationPlanning)
            },
            PerformanceMetrics = new SuccessPerformanceMetricsDto
            {
                HistoricalPerformance = SuccessDataContractMapper.ToContractValue(successInputData.HistoricalPerformance),
                ExpectedKPIs = successInputData.ExpectedKPIs
                    .OrderBy(kpi => kpi.KpiName)
                    .Select(kpi => new ExpectedKpiDto
                    {
                        KpiName = kpi.KpiName,
                        TargetValue = kpi.TargetValue,
                        Unit = kpi.Unit
                    })
                    .ToArray(),
                QualityBenchmarks = successInputData.QualityBenchmarks
            },
            AdditionalContext = successInputData.AdditionalContext,
            CreatedAt = successInputData.CreatedAt,
            UpdatedAt = successInputData.UpdatedAt
        };
    }

    public static bool IsReadyForPrediction(this SuccessInputData successInputData)
    {
        var hasRequiredPlanningIndicators = successInputData.ProjectGoalsClarity is >= 1 and <= 10
                                          && successInputData.RequirementsStability is >= 1 and <= 10;

        return hasRequiredPlanningIndicators
               && (successInputData.TeamCapabilityAlignment.HasValue
               || successInputData.ToolTechnologyReadiness.HasValue
               || successInputData.RiskMitigationPlanning.HasValue);
    }
}
