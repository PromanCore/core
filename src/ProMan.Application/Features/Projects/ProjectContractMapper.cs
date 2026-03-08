using System.Globalization;
using ProMan.Domain.Enums;

namespace ProMan.Application.Features.Projects;

internal static class ProjectContractMapper
{
    public const string InvalidProjectTypeMessage =
        "Invalid project type. Allowed values: Web, Mobile, Desktop, API, Data, AI/ML, Embedded, Other";
    public const string InvalidStatusFilterMessage =
        "Invalid status filter. Allowed values: Active, Completed, Archived";
    public const string InvalidUpdateStatusMessage =
        "Invalid status. Allowed values: Active, Completed, Archived";
    public const string InvalidDateMessage = "Dates must be in ISO 8601 format (YYYY-MM-DD)";

    private static readonly Dictionary<string, ProjectType> ProjectTypeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Web"] = ProjectType.Web,
        ["Mobile"] = ProjectType.Mobile,
        ["Desktop"] = ProjectType.Desktop,
        ["API"] = ProjectType.API,
        ["Data"] = ProjectType.Data,
        ["AI/ML"] = ProjectType.AiMl,
        ["AiMl"] = ProjectType.AiMl,
        ["Embedded"] = ProjectType.Embedded,
        ["Other"] = ProjectType.Other
    };

    private static readonly Dictionary<string, ProjectStatus> ProjectStatusMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Active"] = ProjectStatus.Active,
        ["Completed"] = ProjectStatus.Completed,
        ["Archived"] = ProjectStatus.Archived
    };

    public static bool TryParseProjectType(string? value, out ProjectType? projectType)
    {
        projectType = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!ProjectTypeMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        projectType = parsedValue;
        return true;
    }

    public static bool TryParseProjectStatus(string? value, out ProjectStatus projectStatus)
    {
        projectStatus = default;
        return !string.IsNullOrWhiteSpace(value)
               && ProjectStatusMap.TryGetValue(value.Trim(), out projectStatus);
    }

    public static bool TryParseDate(string? value, out DateOnly? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var parsedDate))
            return false;

        date = parsedDate;
        return true;
    }

    public static string? NormalizeOptionalString(string? value)
    {
        if (value is null)
            return null;

        var trimmedValue = value.Trim();
        return trimmedValue.Length == 0 ? null : trimmedValue;
    }

    public static string? ToContractValue(ProjectType? projectType)
    {
        return projectType switch
        {
            null => null,
            ProjectType.AiMl => "AI/ML",
            _ => projectType.Value.ToString()
        };
    }

    public static string ToContractValue(ProjectStatus projectStatus)
    {
        return projectStatus.ToString();
    }

    public static string ToContractValue(AnalysisStatus analysisStatus)
    {
        return analysisStatus switch
        {
            AnalysisStatus.NotStarted => "not_started",
            AnalysisStatus.InProgress => "in_progress",
            AnalysisStatus.Completed => "completed",
            AnalysisStatus.Failed => "failed",
            _ => "not_started"
        };
    }
}
