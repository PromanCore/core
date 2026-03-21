using ProMan.Application.Features.Projects;
using ProMan.Domain.Enums;

namespace ProMan.Application.Features.RiskData;

internal static class RiskDataContractMapper
{
    public const string ProjectSizeRequiredMessage = "Project size is required";
    public const string InvalidFieldValuesMessage = "Invalid field values";
    public const string NoFieldsForUpdateMessage = "At least one field must be provided for update";
    public const string NoRiskDataFoundMessage = "No risk data found for this project. Please enter risk data first";
    public const string InvalidProjectSizeMessage = "Invalid project size. Allowed values: Small, Medium, Large, Enterprise";
    public const string InvalidBudgetRangeMessage =
        "Invalid budget range. Allowed values: Under50K, 50K-200K, 200K-500K, 500K-1M, Over1M";
    public const string InvalidTimelineDurationMessage =
        "Invalid timeline duration. Allowed values: Under1Month, 1-3Months, 3-6Months, 6-12Months, Over12Months";
    public const string InvalidResourceAvailabilityMessage =
        "Invalid resource availability. Allowed values: Scarce, Limited, Adequate, Abundant";
    public const string InvalidTeamExperienceLevelMessage =
        "Invalid team experience level. Allowed values: MostlyJunior, Mixed, MostlySenior, Expert";
    public const string InvalidTechnologyComplexityMessage =
        "Invalid technology complexity. Allowed values: Low, Medium, High, VeryHigh";
    public const string InvalidExternalDependenciesCountMessage =
        "External dependencies count must be an integer between 0 and 50";

    private static readonly Dictionary<string, ProjectSize> ProjectSizeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Small"] = ProjectSize.Small,
        ["Medium"] = ProjectSize.Medium,
        ["Large"] = ProjectSize.Large,
        ["Enterprise"] = ProjectSize.Enterprise
    };

    private static readonly Dictionary<string, BudgetRange> BudgetRangeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Under50K"] = BudgetRange.Under50K,
        ["50K-200K"] = BudgetRange.From50KTo200K,
        ["200K-500K"] = BudgetRange.From200KTo500K,
        ["500K-1M"] = BudgetRange.From500KTo1M,
        ["Over1M"] = BudgetRange.Over1M
    };

    private static readonly Dictionary<string, TimelineDuration> TimelineDurationMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Under1Month"] = TimelineDuration.Under1Month,
        ["1-3Months"] = TimelineDuration.From1To3Months,
        ["3-6Months"] = TimelineDuration.From3To6Months,
        ["6-12Months"] = TimelineDuration.From6To12Months,
        ["Over12Months"] = TimelineDuration.Over12Months
    };

    private static readonly Dictionary<string, ResourceAvailability> ResourceAvailabilityMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Scarce"] = ResourceAvailability.Scarce,
        ["Limited"] = ResourceAvailability.Limited,
        ["Adequate"] = ResourceAvailability.Adequate,
        ["Abundant"] = ResourceAvailability.Abundant
    };

    private static readonly Dictionary<string, TeamExperienceLevel> TeamExperienceLevelMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MostlyJunior"] = TeamExperienceLevel.MostlyJunior,
        ["Mixed"] = TeamExperienceLevel.Mixed,
        ["MostlySenior"] = TeamExperienceLevel.MostlySenior,
        ["Expert"] = TeamExperienceLevel.Expert
    };

    private static readonly Dictionary<string, TechnologyComplexity> TechnologyComplexityMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Low"] = TechnologyComplexity.Low,
        ["Medium"] = TechnologyComplexity.Medium,
        ["High"] = TechnologyComplexity.High,
        ["VeryHigh"] = TechnologyComplexity.VeryHigh
    };

    public static bool TryParseProjectType(string? value, out ProjectType? projectType)
    {
        return ProjectContractMapper.TryParseProjectType(value, out projectType);
    }

    public static bool TryParseProjectSize(string? value, out ProjectSize? projectSize)
    {
        projectSize = null;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        if (!ProjectSizeMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        projectSize = parsedValue;
        return true;
    }

    public static bool TryParseBudgetRange(string? value, out BudgetRange? budgetRange)
    {
        budgetRange = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!BudgetRangeMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        budgetRange = parsedValue;
        return true;
    }

    public static bool TryParseTimelineDuration(string? value, out TimelineDuration? timelineDuration)
    {
        timelineDuration = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!TimelineDurationMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        timelineDuration = parsedValue;
        return true;
    }

    public static bool TryParseResourceAvailability(string? value, out ResourceAvailability? resourceAvailability)
    {
        resourceAvailability = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!ResourceAvailabilityMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        resourceAvailability = parsedValue;
        return true;
    }

    public static bool TryParseTeamExperienceLevel(string? value, out TeamExperienceLevel? teamExperienceLevel)
    {
        teamExperienceLevel = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!TeamExperienceLevelMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        teamExperienceLevel = parsedValue;
        return true;
    }

    public static bool TryParseTechnologyComplexity(string? value, out TechnologyComplexity? technologyComplexity)
    {
        technologyComplexity = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!TechnologyComplexityMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        technologyComplexity = parsedValue;
        return true;
    }

    public static string? NormalizeOptionalString(string? value)
    {
        if (value is null)
            return null;

        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    public static string? ToContractValue(ProjectType? projectType)
    {
        return ProjectContractMapper.ToContractValue(projectType);
    }

    public static string ToContractValue(ProjectSize projectSize)
    {
        return projectSize.ToString();
    }

    public static string? ToContractValue(BudgetRange? budgetRange)
    {
        return budgetRange switch
        {
            null => null,
            BudgetRange.Under50K => "Under50K",
            BudgetRange.From50KTo200K => "50K-200K",
            BudgetRange.From200KTo500K => "200K-500K",
            BudgetRange.From500KTo1M => "500K-1M",
            BudgetRange.Over1M => "Over1M",
            _ => null
        };
    }

    public static string? ToContractValue(TimelineDuration? timelineDuration)
    {
        return timelineDuration switch
        {
            null => null,
            TimelineDuration.Under1Month => "Under1Month",
            TimelineDuration.From1To3Months => "1-3Months",
            TimelineDuration.From3To6Months => "3-6Months",
            TimelineDuration.From6To12Months => "6-12Months",
            TimelineDuration.Over12Months => "Over12Months",
            _ => null
        };
    }

    public static string? ToContractValue(ResourceAvailability? resourceAvailability)
    {
        return resourceAvailability?.ToString();
    }

    public static string? ToContractValue(TeamExperienceLevel? teamExperienceLevel)
    {
        return teamExperienceLevel?.ToString();
    }

    public static string? ToContractValue(TechnologyComplexity? technologyComplexity)
    {
        return technologyComplexity?.ToString();
    }
}
