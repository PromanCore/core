using ProMan.Domain.Enums;

namespace ProMan.Application.Features.TeamMembers;

internal static class TeamMembersContractMapper
{
    public const string InvalidExperienceLevelMessage =
        "Invalid experience level. Allowed values: Junior, Mid, Senior, Lead";
    public const string InvalidProficiencyLevelMessage =
        "Invalid proficiency level. Allowed values: Beginner, Intermediate, Advanced, Expert";

    private static readonly Dictionary<string, ExperienceLevel> ExperienceLevelMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Junior"] = ExperienceLevel.Junior,
            ["Mid"] = ExperienceLevel.Mid,
            ["Senior"] = ExperienceLevel.Senior,
            ["Lead"] = ExperienceLevel.Lead
        };

    private static readonly Dictionary<string, ProficiencyLevel> ProficiencyLevelMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Beginner"] = ProficiencyLevel.Beginner,
            ["Intermediate"] = ProficiencyLevel.Intermediate,
            ["Advanced"] = ProficiencyLevel.Advanced,
            ["Expert"] = ProficiencyLevel.Expert
        };

    public static bool TryParseExperienceLevel(string? value, out ExperienceLevel? experienceLevel)
    {
        experienceLevel = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!ExperienceLevelMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        experienceLevel = parsedValue;
        return true;
    }

    public static bool TryParseProficiencyLevel(string? value, out ProficiencyLevel? proficiencyLevel)
    {
        proficiencyLevel = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!ProficiencyLevelMap.TryGetValue(value.Trim(), out var parsedValue))
            return false;

        proficiencyLevel = parsedValue;
        return true;
    }

    public static string? NormalizeOptionalString(string? value)
    {
        if (value is null)
            return null;

        var trimmedValue = value.Trim();
        return trimmedValue.Length == 0 ? null : trimmedValue;
    }

    public static string? ToContractValue(ExperienceLevel? experienceLevel)
    {
        return experienceLevel?.ToString();
    }

    public static string? ToContractValue(ProficiencyLevel? proficiencyLevel)
    {
        return proficiencyLevel?.ToString();
    }
}
