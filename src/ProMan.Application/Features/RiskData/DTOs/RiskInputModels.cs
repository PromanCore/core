using System.Text.Json.Serialization;

namespace ProMan.Application.Features.RiskData.DTOs;

public class RiskProjectCharacteristicsInput
{
    private string? _projectType;
    private string? _projectSize;
    private string? _industryDomain;

    [JsonIgnore]
    public bool HasProjectType { get; private set; }

    [JsonIgnore]
    public bool HasProjectSize { get; private set; }

    [JsonIgnore]
    public bool HasIndustryDomain { get; private set; }

    [JsonIgnore]
    public bool HasAny => HasProjectType || HasProjectSize || HasIndustryDomain;

    public string? ProjectType
    {
        get => _projectType;
        set
        {
            _projectType = value;
            HasProjectType = true;
        }
    }

    public string? ProjectSize
    {
        get => _projectSize;
        set
        {
            _projectSize = value;
            HasProjectSize = true;
        }
    }

    public string? IndustryDomain
    {
        get => _industryDomain;
        set
        {
            _industryDomain = value;
            HasIndustryDomain = true;
        }
    }
}

public class RiskProjectConstraintsInput
{
    private string? _budgetRange;
    private string? _timelineDuration;
    private string? _resourceAvailability;

    [JsonIgnore]
    public bool HasBudgetRange { get; private set; }

    [JsonIgnore]
    public bool HasTimelineDuration { get; private set; }

    [JsonIgnore]
    public bool HasResourceAvailability { get; private set; }

    [JsonIgnore]
    public bool HasAny => HasBudgetRange || HasTimelineDuration || HasResourceAvailability;

    public string? BudgetRange
    {
        get => _budgetRange;
        set
        {
            _budgetRange = value;
            HasBudgetRange = true;
        }
    }

    public string? TimelineDuration
    {
        get => _timelineDuration;
        set
        {
            _timelineDuration = value;
            HasTimelineDuration = true;
        }
    }

    public string? ResourceAvailability
    {
        get => _resourceAvailability;
        set
        {
            _resourceAvailability = value;
            HasResourceAvailability = true;
        }
    }
}

public class RiskExternalDependenciesInput
{
    private int? _count;
    private string? _description;

    [JsonIgnore]
    public bool HasCount { get; private set; }

    [JsonIgnore]
    public bool HasDescription { get; private set; }

    [JsonIgnore]
    public bool HasAny => HasCount || HasDescription;

    public int? Count
    {
        get => _count;
        set
        {
            _count = value;
            HasCount = true;
        }
    }

    public string? Description
    {
        get => _description;
        set
        {
            _description = value;
            HasDescription = true;
        }
    }
}

public class RiskOperationalFactorsInput
{
    private string? _teamExperienceLevel;
    private string? _technologyComplexity;

    [JsonIgnore]
    public bool HasTeamExperienceLevel { get; private set; }

    [JsonIgnore]
    public bool HasTechnologyComplexity { get; private set; }

    [JsonIgnore]
    public bool HasAny => HasTeamExperienceLevel || HasTechnologyComplexity || (ExternalDependencies?.HasAny ?? false);

    public string? TeamExperienceLevel
    {
        get => _teamExperienceLevel;
        set
        {
            _teamExperienceLevel = value;
            HasTeamExperienceLevel = true;
        }
    }

    public string? TechnologyComplexity
    {
        get => _technologyComplexity;
        set
        {
            _technologyComplexity = value;
            HasTechnologyComplexity = true;
        }
    }

    public RiskExternalDependenciesInput? ExternalDependencies { get; set; }
}
// Risk models mapping
