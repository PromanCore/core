using ProMan.Domain.Enums;

namespace ProMan.Application.Features.SuccessPrediction;

internal static class SuccessPredictionContractMapper
{
    public const string NoSuccessDataMessage = "Please enter success prediction data before requesting prediction";
    public const string InsufficientSuccessDataMessage =
        "Insufficient data for success prediction. Please provide at least project goals clarity, requirements stability, and one execution readiness indicator";
    public const string PredictionInProgressMessage =
        "A success prediction is already in progress for this project. Please wait for it to complete";
    public const string NoResultsFoundMessage = "No success prediction results found for this project";
    public const string PredictionNotFoundMessage = "Success prediction not found";

    public static string ToContractValue(AnalysisType analysisType)
    {
        return analysisType.ToString();
    }
}
