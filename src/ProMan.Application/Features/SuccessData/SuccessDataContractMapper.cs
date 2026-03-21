using ProMan.Domain.Enums;

namespace ProMan.Application.Features.SuccessData;

internal static class SuccessDataContractMapper
{
    public const string RequiredPlanningIndicatorsMessage = "Project goals clarity and requirements stability are required";
    public const string ProjectGoalsClarityRequiredMessage = "Project goals clarity is required";
    public const string RequirementsStabilityRequiredMessage = "Requirements stability is required";
    public const string InvalidFieldValuesMessage = "Invalid field values";
    public const string MaxKpisMessage = "Maximum 20 KPIs are allowed";
    public const string KpiNameRequiredMessage = "Each KPI must have a name";
    public const string NoFieldsForUpdateMessage = "At least one field must be provided for update";
    public const string NoSuccessDataFoundMessage = "No success prediction data found for this project. Please enter data first";

    public const string ProjectGoalsClarityRangeMessage = "projectGoalsClarity must be an integer between 1 and 10";
    public const string RequirementsStabilityRangeMessage = "requirementsStability must be an integer between 1 and 10";
    public const string TeamCapabilityAlignmentRangeMessage = "teamCapabilityAlignment must be an integer between 1 and 10";
    public const string ToolTechnologyReadinessRangeMessage = "toolTechnologyReadiness must be an integer between 1 and 10";
    public const string QualityBenchmarksRangeMessage = "qualityBenchmarks must be an integer between 1 and 10";
    public const string InvalidStakeholderInvolvementMessage =
        "Invalid stakeholder involvement. Allowed values: Minimal, Low, Moderate, High, VeryHigh";
    public const string InvalidRiskMitigationPlanningMessage =
        "Invalid risk mitigation planning. Allowed values: None, Basic, Moderate, Comprehensive";
    public const string InvalidHistoricalPerformanceMessage =
        "Invalid historical performance. Allowed values: NoHistory, Poor, Average, Good, Excellent";

    private static readonly Dictionary<string, StakeholderInvolvement> StakeholderInvolvementMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Minimal"] = StakeholderInvolvement.Minimal,
            ["Low"] = StakeholderInvolvement.Low,
            ["Moderate"] = StakeholderInvolvement.Moderate,
            ["High"] = StakeholderInvolvement.High,
            ["VeryHigh"] = StakeholderInvolvement.VeryHigh
        };

    private static readonly Dictionary<string, RiskMitigationPlanning> RiskMitigationPlanningMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["None"] = RiskMitigationPlanning.None,
            ["Basic"] = RiskMitigationPlanning.Basic,
            ["Moderate"] = RiskMitigationPlanning.Moderate,
            ["Comprehensive"] = RiskMitigationPlanning.Comprehensive
        };

    private static readonly Dictionary<string, HistoricalPerformance> HistoricalPerformanceMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["NoHistory"] = HistoricalPerformance.NoHistory,
            ["Poor"] = HistoricalPerformance.Poor,
            ["Average"] = HistoricalPerformance.Average,
            ["Good"] = HistoricalPerformance.Good,
            ["Excellent"] = HistoricalPerformance.Excellent
        };

    public static bool TryParseStakeholderInvolvement(
        string? value,
        out StakeholderInvolvement? stakeholderInvolvement)
    {
        stakeholderInvolvement = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!StakeholderInvolvementMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        stakeholderInvolvement = parsedValue;
        return true;
    }

    public static bool TryParseRiskMitigationPlanning(
        string? value,
        out RiskMitigationPlanning? riskMitigationPlanning)
    {
        riskMitigationPlanning = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!RiskMitigationPlanningMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        riskMitigationPlanning = parsedValue;
        return true;
    }

    public static bool TryParseHistoricalPerformance(
        string? value,
        out HistoricalPerformance? historicalPerformance)
    {
        historicalPerformance = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!HistoricalPerformanceMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        historicalPerformance = parsedValue;
        return true;
    }

    public static string? NormalizeOptionalString(string? value)
    {
        if (value is null)
            return null;

        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    public static string? ToContractValue(StakeholderInvolvement? stakeholderInvolvement)
    {
        return stakeholderInvolvement?.ToString();
    }

    public static string? ToContractValue(RiskMitigationPlanning? riskMitigationPlanning)
    {
        return riskMitigationPlanning?.ToString();
    }

    public static string? ToContractValue(HistoricalPerformance? historicalPerformance)
    {
        return historicalPerformance?.ToString();
    }
}
