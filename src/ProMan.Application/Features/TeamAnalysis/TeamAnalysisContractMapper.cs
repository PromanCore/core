using ProMan.Domain.Enums;

namespace ProMan.Application.Features.TeamAnalysis;

internal static class TeamAnalysisContractMapper
{
    public const string InvalidAnalysisTypeMessage = "Invalid analysis type. Allowed values: Individual, Team";
    public const string InvalidAnalysisIdFormatMessage = "Invalid analysisId format";
    public const string IndividualAnalysisInProgressMessage =
        "An analysis is already in progress for this team member. Please wait for it to complete";
    public const string TeamAnalysisInProgressMessage =
        "A team analysis is already in progress for this project. Please wait for it to complete";
    public const string NoTeamAnalysisResultsFoundMessage = "No team analysis results found for this project";
    public const string TeamAnalysisNotFoundMessage = "Team analysis not found for this project";
    public const string NoIndividualAnalysisResultsFoundMessage = "No individual analysis results found for this team member";
    public const string IndividualAnalysisNotFoundMessage = "Individual analysis not found for this team member";
    public const string InsufficientMemberDataMessage =
        "Insufficient member data for analysis. Please add at least a name and one skill";
    public const string EmptyTeamMessage =
        "Cannot analyze an empty team. Please add team members first";

    private static readonly Dictionary<string, AnalysisType> AnalysisTypeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Individual"] = AnalysisType.Individual,
        ["Team"] = AnalysisType.Team
    };

    public static bool TryParseHistoryAnalysisType(string? value, out AnalysisType analysisType)
    {
        analysisType = default;
        return !string.IsNullOrWhiteSpace(value)
               && AnalysisTypeMap.TryGetValue(value.Trim(), out analysisType);
    }

    public static string ToContractValue(AnalysisType analysisType)
    {
        return analysisType.ToString();
    }
}
