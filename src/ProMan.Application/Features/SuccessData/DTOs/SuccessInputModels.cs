using System.Text.Json.Serialization;

namespace ProMan.Application.Features.SuccessData.DTOs;

public class SuccessPlanningIndicatorsInput
{
    private int? _projectGoalsClarity;
    private int? _requirementsStability;
    private string? _stakeholderInvolvement;

    [JsonIgnore]
    public bool HasProjectGoalsClarity { get; private set; }

    [JsonIgnore]
    public bool HasRequirementsStability { get; private set; }

    [JsonIgnore]
    public bool HasStakeholderInvolvement { get; private set; }

    [JsonIgnore]
    public bool HasAny => HasProjectGoalsClarity || HasRequirementsStability || HasStakeholderInvolvement;

    public int? ProjectGoalsClarity
    {
        get => _projectGoalsClarity;
        set
        {
            _projectGoalsClarity = value;
            HasProjectGoalsClarity = true;
        }
    }

    public int? RequirementsStability
    {
        get => _requirementsStability;
        set
        {
            _requirementsStability = value;
            HasRequirementsStability = true;
        }
    }

    public string? StakeholderInvolvement
    {
        get => _stakeholderInvolvement;
        set
        {
            _stakeholderInvolvement = value;
            HasStakeholderInvolvement = true;
        }
    }
}

public class SuccessExecutionReadinessInput
{
    private int? _teamCapabilityAlignment;
    private int? _toolTechnologyReadiness;
    private string? _riskMitigationPlanning;

    [JsonIgnore]
    public bool HasTeamCapabilityAlignment { get; private set; }

    [JsonIgnore]
    public bool HasToolTechnologyReadiness { get; private set; }

    [JsonIgnore]
    public bool HasRiskMitigationPlanning { get; private set; }

    [JsonIgnore]
    public bool HasAny => HasTeamCapabilityAlignment || HasToolTechnologyReadiness || HasRiskMitigationPlanning;

    public int? TeamCapabilityAlignment
    {
        get => _teamCapabilityAlignment;
        set
        {
            _teamCapabilityAlignment = value;
            HasTeamCapabilityAlignment = true;
        }
    }

    public int? ToolTechnologyReadiness
    {
        get => _toolTechnologyReadiness;
        set
        {
            _toolTechnologyReadiness = value;
            HasToolTechnologyReadiness = true;
        }
    }

    public string? RiskMitigationPlanning
    {
        get => _riskMitigationPlanning;
        set
        {
            _riskMitigationPlanning = value;
            HasRiskMitigationPlanning = true;
        }
    }
}

public class SuccessExpectedKpiInput
{
    public string? KpiName { get; set; }
    public string? TargetValue { get; set; }
    public string? Unit { get; set; }
}

public class SuccessPerformanceMetricsInput
{
    private string? _historicalPerformance;
    private List<SuccessExpectedKpiInput>? _expectedKpis;
    private int? _qualityBenchmarks;

    [JsonIgnore]
    public bool HasHistoricalPerformance { get; private set; }

    [JsonIgnore]
    public bool HasExpectedKpis { get; private set; }

    [JsonIgnore]
    public bool HasQualityBenchmarks { get; private set; }

    [JsonIgnore]
    public bool HasAny => HasHistoricalPerformance || HasExpectedKpis || HasQualityBenchmarks;

    public string? HistoricalPerformance
    {
        get => _historicalPerformance;
        set
        {
            _historicalPerformance = value;
            HasHistoricalPerformance = true;
        }
    }

    public List<SuccessExpectedKpiInput>? ExpectedKPIs
    {
        get => _expectedKpis;
        set
        {
            _expectedKpis = value;
            HasExpectedKpis = true;
        }
    }

    public int? QualityBenchmarks
    {
        get => _qualityBenchmarks;
        set
        {
            _qualityBenchmarks = value;
            HasQualityBenchmarks = true;
        }
    }
}
// Success models mapping
