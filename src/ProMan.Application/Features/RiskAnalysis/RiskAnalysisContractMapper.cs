using ProMan.Domain.Enums;

namespace ProMan.Application.Features.RiskAnalysis;

internal static class RiskAnalysisContractMapper
{
    public const string NoRiskDataMessage = "Please enter risk analysis data before requesting analysis";
    public const string InsufficientRiskDataMessage =
        "Insufficient data for risk analysis. Please provide at least project size and two constraint or operational factor fields";
    public const string AnalysisInProgressMessage =
        "A risk analysis is already in progress for this project. Please wait for it to complete";
    public const string NoResultsFoundMessage = "No risk analysis results found for this project";
    public const string RiskAnalysisNotFoundMessage = "Risk analysis not found";

    public static string ToContractValue(AnalysisType analysisType)
    {
        return analysisType.ToString();
    }
}
