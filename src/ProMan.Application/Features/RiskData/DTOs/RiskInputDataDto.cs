using ProMan.Domain.Entities;

namespace ProMan.Application.Features.RiskData.DTOs;

public class RiskInputDataDto
{
    public Guid Id { get; set; }
    public RiskProjectCharacteristicsDto ProjectCharacteristics { get; set; } = new();
    public RiskProjectConstraintsDto ProjectConstraints { get; set; } = new();
    public RiskOperationalFactorsDto OperationalFactors { get; set; } = new();
    public string? AdditionalContext { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class RiskProjectCharacteristicsDto
{
    public string? ProjectType { get; set; }
    public string? ProjectSize { get; set; }
    public string? IndustryDomain { get; set; }
}

public class RiskProjectConstraintsDto
{
    public string? BudgetRange { get; set; }
    public string? TimelineDuration { get; set; }
    public string? ResourceAvailability { get; set; }
}

public class RiskOperationalFactorsDto
{
    public string? TeamExperienceLevel { get; set; }
    public string? TechnologyComplexity { get; set; }
    public RiskExternalDependenciesDto ExternalDependencies { get; set; } = new();
}

public class RiskExternalDependenciesDto
{
    public int? Count { get; set; }
    public string? Description { get; set; }
}

public class RiskPreFillSuggestionsDto
{
    public RiskPreFillSuggestionDto? ProjectType { get; set; }
    public RiskPreFillSuggestionDto? IndustryDomain { get; set; }
    public RiskPreFillSuggestionDto? TeamExperienceLevel { get; set; }
}

public class RiskPreFillSuggestionDto
{
    public string SuggestedValue { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Confidence { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class EnterRiskDataResultDto
{
    public RiskInputDataDto Data { get; set; } = new();
    public bool ExistingDataFound { get; set; }
    public RiskPreFillSuggestionsDto? PreFillSuggestions { get; set; }
}

public class GetRiskInputDataResultDto
{
    public RiskInputDataDto? Data { get; set; }
    public bool ReadyForAnalysis { get; set; }
}

internal static class RiskInputDataDtoMapper
{
    public static RiskInputDataDto ToDto(this RiskInputData riskInputData)
    {
        return new RiskInputDataDto
        {
            Id = riskInputData.Id,
            ProjectCharacteristics = new RiskProjectCharacteristicsDto
            {
                ProjectType = RiskDataContractMapper.ToContractValue(riskInputData.ProjectType),
                ProjectSize = RiskDataContractMapper.ToContractValue(riskInputData.ProjectSize),
                IndustryDomain = riskInputData.IndustryDomain
            },
            ProjectConstraints = new RiskProjectConstraintsDto
            {
                BudgetRange = RiskDataContractMapper.ToContractValue(riskInputData.BudgetRange),
                TimelineDuration = RiskDataContractMapper.ToContractValue(riskInputData.TimelineDuration),
                ResourceAvailability = RiskDataContractMapper.ToContractValue(riskInputData.ResourceAvailability)
            },
            OperationalFactors = new RiskOperationalFactorsDto
            {
                TeamExperienceLevel = RiskDataContractMapper.ToContractValue(riskInputData.TeamExperienceLevel),
                TechnologyComplexity = RiskDataContractMapper.ToContractValue(riskInputData.TechnologyComplexity),
                ExternalDependencies = new RiskExternalDependenciesDto
                {
                    Count = riskInputData.ExternalDependenciesCount,
                    Description = riskInputData.ExternalDependenciesDescription
                }
            },
            AdditionalContext = riskInputData.AdditionalContext,
            CreatedAt = riskInputData.CreatedAt,
            UpdatedAt = riskInputData.UpdatedAt
        };
    }

    public static bool IsReadyForAnalysis(this RiskInputData riskInputData)
    {
        var supportingFieldCount = 0;

        if (riskInputData.BudgetRange.HasValue)
            supportingFieldCount++;

        if (riskInputData.TimelineDuration.HasValue)
            supportingFieldCount++;

        if (riskInputData.ResourceAvailability.HasValue)
            supportingFieldCount++;

        if (riskInputData.TeamExperienceLevel.HasValue)
            supportingFieldCount++;

        if (riskInputData.TechnologyComplexity.HasValue)
            supportingFieldCount++;

        if (riskInputData.ExternalDependenciesCount.HasValue)
            supportingFieldCount++;

        if (!string.IsNullOrWhiteSpace(riskInputData.ExternalDependenciesDescription))
            supportingFieldCount++;

        return supportingFieldCount >= 2;
    }
}
