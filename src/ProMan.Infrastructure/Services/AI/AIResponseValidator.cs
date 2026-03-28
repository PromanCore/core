using System.Collections;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Domain.Enums;

namespace ProMan.Infrastructure.Services.AI;

public class AIResponseValidator : IAIResponseValidator
{
    private const int MaxTotalTextLength = 50000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly string[] AllowedConfidenceLevels = ["low", "medium", "high"];
    private static readonly string[] AllowedFitLevels = ["PoorFit", "PartialFit", "GoodFit", "ExcellentFit"];
    private static readonly string[] AllowedPotentialLevels = ["Low", "Moderate", "High", "Exceptional"];
    private static readonly string[] AllowedPriorities = ["Low", "Medium", "High"];
    private static readonly string[] AllowedRiskLevels = ["Low", "Medium", "High", "Critical"];
    private static readonly string[] AllowedRiskLikelihoods = ["Low", "Medium", "High"];
    private static readonly string[] AllowedWarningSeverities = ["Info", "Warning", "Critical"];
    private static readonly string[] AllowedImpactLevels = ["Low", "Medium", "High"];

    public AIValidationResult<T> ValidateAndParse<T>(string rawResponse, AnalysisType type)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
            return InvalidResult<T>("AI response was empty.");

        var normalizedResponse = NormalizeResponse(rawResponse);

        object parsedResult;
        try
        {
            parsedResult = DeserializeForType(type, normalizedResponse);
        }
        catch (JsonException ex)
        {
            return InvalidResult<T>($"AI response was not valid JSON: {ex.Message}");
        }

        var stringSlots = new List<StringSlot>();
        SanitizeObjectGraph(parsedResult, stringSlots);
        TruncateStringSlots(stringSlots, MaxTotalTextLength);

        var validation = ValidateTypedResult(parsedResult, type);
        var ratio = validation.TotalExpectedFields == 0
            ? 0d
            : validation.ValidFieldCount / (double)validation.TotalExpectedFields;

        if (ratio < 0.8d)
        {
            return new AIValidationResult<T>
            {
                IsValid = false,
                ValidFieldCount = validation.ValidFieldCount,
                TotalExpectedFields = validation.TotalExpectedFields,
                ValidationErrors = validation.Errors
            };
        }

        if (parsedResult is not T typedResult)
            throw new InvalidOperationException($"Parsed result type '{parsedResult.GetType().Name}' does not match '{typeof(T).Name}'.");

        return new AIValidationResult<T>
        {
            IsValid = true,
            ParsedResult = typedResult,
            IsPartialResponse = validation.ValidFieldCount < validation.TotalExpectedFields,
            ValidFieldCount = validation.ValidFieldCount,
            TotalExpectedFields = validation.TotalExpectedFields,
            ValidationErrors = validation.Errors
        };
    }

    private static object DeserializeForType(AnalysisType type, string normalizedResponse)
    {
        return type switch
        {
            AnalysisType.Individual => JsonSerializer.Deserialize<IndividualAnalysisResponseDto>(normalizedResponse, JsonOptions) ?? new IndividualAnalysisResponseDto(),
            AnalysisType.Team => JsonSerializer.Deserialize<TeamAnalysisResponseDto>(normalizedResponse, JsonOptions) ?? new TeamAnalysisResponseDto(),
            AnalysisType.Risk => JsonSerializer.Deserialize<RiskAnalysisResponseDto>(normalizedResponse, JsonOptions) ?? new RiskAnalysisResponseDto(),
            AnalysisType.Success => JsonSerializer.Deserialize<SuccessPredictionResponseDto>(normalizedResponse, JsonOptions) ?? new SuccessPredictionResponseDto(),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported analysis type.")
        };
    }

    private static ValidationSummary ValidateTypedResult(object parsedResult, AnalysisType type)
    {
        return type switch
        {
            AnalysisType.Individual => ValidateIndividual((IndividualAnalysisResponseDto)parsedResult),
            AnalysisType.Team => ValidateTeam((TeamAnalysisResponseDto)parsedResult),
            AnalysisType.Risk => ValidateRisk((RiskAnalysisResponseDto)parsedResult),
            AnalysisType.Success => ValidateSuccess((SuccessPredictionResponseDto)parsedResult),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported analysis type.")
        };
    }

    private static ValidationSummary ValidateIndividual(IndividualAnalysisResponseDto dto)
    {
        var summary = new ValidationSummary(5);
        summary.AddRequired(ValidateSkillsAdequacyAssessment(dto.SkillsAdequacyAssessment));
        summary.AddRequired(ValidateRoleFitEvaluation(dto.RoleFitEvaluation));
        summary.AddRequired(ValidatePerformancePotential(dto.PerformancePotential));
        summary.AddRequired(ValidateIndividualDevelopmentRecommendations(dto.DevelopmentRecommendations));
        summary.AddRequired(ValidateRequiredString(dto.Summary, 5000, "summary"));
        summary.AddOptional(ValidateOptionalEnum(dto.ConfidenceLevel, AllowedConfidenceLevels, "confidenceLevel"));
        return summary;
    }

    private static ValidationSummary ValidateTeam(TeamAnalysisResponseDto dto)
    {
        var summary = new ValidationSummary(6);
        summary.AddRequired(ValidateTeamCompositionBalance(dto.TeamCompositionBalance));
        summary.AddRequired(ValidateTeamSkillCoverage(dto.SkillCoverageAnalysis));
        summary.AddRequired(ValidateCapabilityGaps(dto.CapabilityGaps));
        summary.AddRequired(ValidateRequiredStringList(dto.TeamStrengths, 1, 1000, "teamStrengths"));
        summary.AddRequired(ValidateTeamOptimizationRecommendations(dto.OptimizationRecommendations));
        summary.AddRequired(ValidateRequiredString(dto.Summary, 5000, "summary"));
        summary.AddOptional(ValidateOptionalEnum(dto.ConfidenceLevel, AllowedConfidenceLevels, "confidenceLevel"));
        return summary;
    }

    private static ValidationSummary ValidateRisk(RiskAnalysisResponseDto dto)
    {
        var summary = new ValidationSummary(5);
        summary.AddRequired(ValidateIdentifiedRisks(dto.IdentifiedRisks));
        summary.AddRequired(ValidateRequiredNumber(dto.OverallRiskHealthScore, 0, 100, "overallRiskHealthScore"));
        summary.AddRequired(ValidatePredictiveWarnings(dto.PredictiveWarnings));
        summary.AddRequired(ValidateRequiredString(
            dto.SummaryAndRecommendations.Summary,
            5000,
            "summaryAndRecommendations.summary"));
        summary.AddRequired(ValidateRiskActionableRecommendations(dto.SummaryAndRecommendations.ActionableRecommendations));
        return summary;
    }

    private static ValidationSummary ValidateSuccess(SuccessPredictionResponseDto dto)
    {
        var summary = new ValidationSummary(7);
        summary.AddRequired(ValidateRequiredNumber(dto.SuccessProbability, 0, 100, "successProbability"));
        summary.AddRequired(ValidateRequiredEnum(dto.ConfidenceLevel, AllowedImpactLevels, "confidenceLevel"));
        summary.AddRequired(ValidateSuccessFactors(dto.KeySuccessFactors, "keySuccessFactors"));
        summary.AddRequired(ValidateSuccessFactors(dto.KeyRiskFactors, "keyRiskFactors"));
        summary.AddRequired(ValidateSuccessImprovementRecommendations(dto.ImprovementRecommendations));
        summary.AddRequired(ValidateSuccessExpectedDeliveryConfidence(dto.ExpectedDeliveryConfidence));
        summary.AddRequired(ValidateRequiredString(dto.Summary, 5000, "summary"));
        return summary;
    }

    private static FieldValidation ValidateSuccessFactors(
        IReadOnlyList<SuccessFactorDto> factors,
        string propertyName)
    {
        if (factors.Count == 0)
            return FieldValidation.Invalid($"{propertyName} must contain at least 1 item.");

        foreach (var factor in factors)
        {
            if (!ValidateRequiredString(factor.Factor, 1000, $"{propertyName}.factor").IsValid
                || !ValidateRequiredEnum(factor.Impact, AllowedImpactLevels, $"{propertyName}.impact").IsValid
                || !ValidateRequiredString(factor.Details, MaxTotalTextLength, $"{propertyName}.details").IsValid)
            {
                return FieldValidation.Invalid($"{propertyName} contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateSuccessImprovementRecommendations(
        IReadOnlyList<SuccessImprovementRecommendationDto> recommendations)
    {
        if (recommendations.Count == 0)
            return FieldValidation.Invalid("improvementRecommendations must contain at least 1 item.");

        foreach (var recommendation in recommendations)
        {
            if (!ValidateRequiredEnum(recommendation.Priority, AllowedPriorities, "improvementRecommendations.priority").IsValid
                || !ValidateRequiredString(
                    recommendation.Recommendation,
                    MaxTotalTextLength,
                    "improvementRecommendations.recommendation").IsValid
                || !ValidateRequiredString(
                    recommendation.ExpectedImpactOnSuccess,
                    MaxTotalTextLength,
                    "improvementRecommendations.expectedImpactOnSuccess").IsValid)
            {
                return FieldValidation.Invalid("improvementRecommendations contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateSuccessExpectedDeliveryConfidence(
        SuccessExpectedDeliveryConfidenceDto dto)
    {
        if (!ValidateRequiredEnum(dto.OnTimeDelivery, AllowedImpactLevels, "expectedDeliveryConfidence.onTimeDelivery").IsValid
            || !ValidateRequiredEnum(dto.OnBudget, AllowedImpactLevels, "expectedDeliveryConfidence.onBudget").IsValid
            || !ValidateRequiredEnum(dto.QualityTargetsMet, AllowedImpactLevels, "expectedDeliveryConfidence.qualityTargetsMet").IsValid)
        {
            return FieldValidation.Invalid("expectedDeliveryConfidence is invalid.");
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateSkillsAdequacyAssessment(IndividualSkillsAdequacyAssessmentDto dto)
    {
        if (!ValidateRequiredNumber(dto.OverallScore, 0, 100, "skillsAdequacyAssessment.overallScore").IsValid)
            return FieldValidation.Invalid("skillsAdequacyAssessment.overallScore must be between 0 and 100.");

        if (!ValidateRequiredString(dto.Details, MaxTotalTextLength, "skillsAdequacyAssessment.details").IsValid)
            return FieldValidation.Invalid("skillsAdequacyAssessment.details is required.");

        if (dto.SkillBreakdown.Count == 0)
            return FieldValidation.Invalid("skillsAdequacyAssessment.skillBreakdown must contain at least 1 item.");

        foreach (var item in dto.SkillBreakdown)
        {
            if (!ValidateRequiredString(item.SkillName, 100, "skillsAdequacyAssessment.skillBreakdown.skillName").IsValid
                || !ValidateRequiredString(item.Adequacy, 100, "skillsAdequacyAssessment.skillBreakdown.adequacy").IsValid
                || !ValidateRequiredString(item.Notes, MaxTotalTextLength, "skillsAdequacyAssessment.skillBreakdown.notes").IsValid)
            {
                return FieldValidation.Invalid("skillsAdequacyAssessment.skillBreakdown contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateRoleFitEvaluation(IndividualRoleFitEvaluationDto dto)
    {
        if (!ValidateRequiredNumber(dto.FitScore, 0, 100, "roleFitEvaluation.fitScore").IsValid
            || !ValidateRequiredEnum(dto.FitLevel, AllowedFitLevels, "roleFitEvaluation.fitLevel").IsValid
            || !ValidateRequiredString(dto.Details, MaxTotalTextLength, "roleFitEvaluation.details").IsValid
            || !ValidateRequiredStringList(dto.SuggestedRoles, 1, 1000, "roleFitEvaluation.suggestedRoles").IsValid)
        {
            return FieldValidation.Invalid("roleFitEvaluation is invalid.");
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidatePerformancePotential(IndividualPerformancePotentialDto dto)
    {
        if (!ValidateRequiredEnum(dto.PotentialLevel, AllowedPotentialLevels, "performancePotential.potentialLevel").IsValid
            || !ValidateRequiredString(dto.Details, MaxTotalTextLength, "performancePotential.details").IsValid
            || !ValidateRequiredStringList(dto.GrowthAreas, 1, MaxTotalTextLength, "performancePotential.growthAreas").IsValid)
        {
            return FieldValidation.Invalid("performancePotential is invalid.");
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateIndividualDevelopmentRecommendations(IReadOnlyList<IndividualDevelopmentRecommendationDto> recommendations)
    {
        if (recommendations.Count == 0)
            return FieldValidation.Invalid("developmentRecommendations must contain at least 1 item.");

        foreach (var recommendation in recommendations)
        {
            if (!ValidateRequiredEnum(recommendation.Priority, AllowedPriorities, "developmentRecommendations.priority").IsValid
                || !ValidateRequiredString(recommendation.Recommendation, MaxTotalTextLength, "developmentRecommendations.recommendation").IsValid
                || !ValidateRequiredString(recommendation.ExpectedImpact, MaxTotalTextLength, "developmentRecommendations.expectedImpact").IsValid
                || !ValidateRequiredString(recommendation.Timeframe, 1000, "developmentRecommendations.timeframe").IsValid)
            {
                return FieldValidation.Invalid("developmentRecommendations contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateTeamCompositionBalance(TeamCompositionBalanceDto dto)
    {
        if (!ValidateRequiredNumber(dto.OverallScore, 0, 100, "teamCompositionBalance.overallScore").IsValid
            || !ValidateRequiredString(dto.Details, MaxTotalTextLength, "teamCompositionBalance.details").IsValid
            || !ValidateRequiredString(dto.RoleBalance, MaxTotalTextLength, "teamCompositionBalance.roleBalance").IsValid
            || !ValidateRequiredString(dto.ExperienceBalance, MaxTotalTextLength, "teamCompositionBalance.experienceBalance").IsValid)
        {
            return FieldValidation.Invalid("teamCompositionBalance is invalid.");
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateTeamSkillCoverage(TeamSkillCoverageAnalysisDto dto)
    {
        if (!ValidateRequiredNumber(dto.CoverageScore, 0, 100, "skillCoverageAnalysis.coverageScore").IsValid
            || !ValidateRequiredStringList(dto.WellCoveredSkills, 1, 1000, "skillCoverageAnalysis.wellCoveredSkills").IsValid
            || !ValidateRequiredStringList(dto.Gaps, 1, MaxTotalTextLength, "skillCoverageAnalysis.gaps").IsValid
            || !ValidateOptionalStringList(dto.Redundancies, MaxTotalTextLength, "skillCoverageAnalysis.redundancies").IsValid)
        {
            return FieldValidation.Invalid("skillCoverageAnalysis is invalid.");
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateCapabilityGaps(IReadOnlyList<TeamCapabilityGapDto> gaps)
    {
        if (gaps.Count == 0)
            return FieldValidation.Invalid("capabilityGaps must contain at least 1 item.");

        foreach (var gap in gaps)
        {
            if (!ValidateRequiredString(gap.GapName, 1000, "capabilityGaps.gapName").IsValid
                || !ValidateRequiredString(gap.Severity, 100, "capabilityGaps.severity").IsValid
                || !ValidateRequiredString(gap.Description, MaxTotalTextLength, "capabilityGaps.description").IsValid
                || !ValidateRequiredString(gap.Recommendation, MaxTotalTextLength, "capabilityGaps.recommendation").IsValid)
            {
                return FieldValidation.Invalid("capabilityGaps contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateTeamOptimizationRecommendations(IReadOnlyList<TeamOptimizationRecommendationDto> recommendations)
    {
        if (recommendations.Count == 0)
            return FieldValidation.Invalid("optimizationRecommendations must contain at least 1 item.");

        foreach (var recommendation in recommendations)
        {
            if (!ValidateRequiredEnum(recommendation.Priority, AllowedPriorities, "optimizationRecommendations.priority").IsValid
                || !ValidateRequiredString(recommendation.Recommendation, MaxTotalTextLength, "optimizationRecommendations.recommendation").IsValid
                || !ValidateRequiredString(recommendation.ExpectedImpact, MaxTotalTextLength, "optimizationRecommendations.expectedImpact").IsValid)
            {
                return FieldValidation.Invalid("optimizationRecommendations contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateIdentifiedRisks(IReadOnlyList<IdentifiedRiskDto> risks)
    {
        if (risks.Count == 0)
            return FieldValidation.Invalid("identifiedRisks must contain at least 1 item.");

        foreach (var risk in risks)
        {
            if (!ValidateRequiredString(risk.RiskName, 500, "identifiedRisks.riskName").IsValid
                || !ValidateRequiredString(risk.Description, MaxTotalTextLength, "identifiedRisks.description").IsValid
                || !ValidateRequiredEnum(risk.Level, AllowedRiskLevels, "identifiedRisks.level").IsValid
                || !ValidateRequiredString(risk.Category, 100, "identifiedRisks.category").IsValid
                || !ValidateRequiredEnum(risk.Likelihood, AllowedRiskLikelihoods, "identifiedRisks.likelihood").IsValid
                || !ValidateRequiredEnum(risk.Impact, AllowedRiskLikelihoods, "identifiedRisks.impact").IsValid
                || !ValidateRequiredString(
                    risk.MitigationRecommendation,
                    MaxTotalTextLength,
                    "identifiedRisks.mitigationRecommendation").IsValid)
            {
                return FieldValidation.Invalid("identifiedRisks contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidatePredictiveWarnings(IReadOnlyList<RiskPredictiveWarningDto> warnings)
    {
        if (warnings.Count == 0)
            return FieldValidation.Invalid("predictiveWarnings must contain at least 1 item.");

        foreach (var warning in warnings)
        {
            if (!ValidateRequiredString(warning.Warning, 1000, "predictiveWarnings.warning").IsValid
                || !ValidateRequiredEnum(warning.Severity, AllowedWarningSeverities, "predictiveWarnings.severity").IsValid
                || !ValidateRequiredString(warning.Details, MaxTotalTextLength, "predictiveWarnings.details").IsValid)
            {
                return FieldValidation.Invalid("predictiveWarnings contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateRiskActionableRecommendations(
        IReadOnlyList<RiskActionableRecommendationDto> recommendations)
    {
        if (recommendations.Count == 0)
            return FieldValidation.Invalid("summaryAndRecommendations.actionableRecommendations must contain at least 1 item.");

        foreach (var recommendation in recommendations)
        {
            if (!ValidateRequiredEnum(
                    recommendation.Priority,
                    AllowedPriorities,
                    "summaryAndRecommendations.actionableRecommendations.priority").IsValid
                || !ValidateRequiredString(
                    recommendation.Recommendation,
                    MaxTotalTextLength,
                    "summaryAndRecommendations.actionableRecommendations.recommendation").IsValid
                || !ValidateRequiredString(
                    recommendation.ExpectedImpact,
                    MaxTotalTextLength,
                    "summaryAndRecommendations.actionableRecommendations.expectedImpact").IsValid)
            {
                return FieldValidation.Invalid("summaryAndRecommendations.actionableRecommendations contains invalid items.");
            }
        }

        return FieldValidation.Valid();
    }

    private static FieldValidation ValidateRequiredString(string? value, int maxLength, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return FieldValidation.Invalid($"{propertyName} is required.");

        return value.Length > maxLength
            ? FieldValidation.Invalid($"{propertyName} exceeds the maximum length of {maxLength}.")
            : FieldValidation.Valid();
    }

    private static FieldValidation ValidateRequiredNumber(int? value, int minValue, int maxValue, string propertyName)
    {
        if (!value.HasValue)
            return FieldValidation.Invalid($"{propertyName} is required.");

        return value.Value < minValue || value.Value > maxValue
            ? FieldValidation.Invalid($"{propertyName} must be between {minValue} and {maxValue}.")
            : FieldValidation.Valid();
    }

    private static FieldValidation ValidateRequiredEnum(string? value, IReadOnlyCollection<string> allowedValues, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return FieldValidation.Invalid($"{propertyName} is required.");

        return allowedValues.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase)
            ? FieldValidation.Valid()
            : FieldValidation.Invalid($"{propertyName} has an unsupported value.");
    }

    private static FieldValidation ValidateOptionalEnum(string? value, IReadOnlyCollection<string> allowedValues, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return FieldValidation.Valid();

        return allowedValues.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase)
            ? FieldValidation.Valid()
            : FieldValidation.Invalid($"{propertyName} has an unsupported value.");
    }

    private static FieldValidation ValidateRequiredStringList(IReadOnlyList<string> values, int minimumItemCount, int maxItemLength, string propertyName)
    {
        if (values.Count < minimumItemCount)
            return FieldValidation.Invalid($"{propertyName} must contain at least {minimumItemCount} item(s).");

        return values.All(value => !string.IsNullOrWhiteSpace(value) && value.Length <= maxItemLength)
            ? FieldValidation.Valid()
            : FieldValidation.Invalid($"{propertyName} contains invalid values.");
    }

    private static FieldValidation ValidateOptionalStringList(IReadOnlyList<string> values, int maxItemLength, string propertyName)
    {
        return values.All(value => !string.IsNullOrWhiteSpace(value) && value.Length <= maxItemLength)
            ? FieldValidation.Valid()
            : FieldValidation.Invalid($"{propertyName} contains invalid values.");
    }

    private static string NormalizeResponse(string rawResponse)
    {
        var trimmed = rawResponse.Trim();

        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
            return trimmed;

        var firstLineBreak = trimmed.IndexOf('\n');
        var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);

        if (firstLineBreak < 0 || lastFence <= firstLineBreak)
            return trimmed;

        return trimmed[(firstLineBreak + 1)..lastFence].Trim();
    }

    private static void SanitizeObjectGraph(object? value, ICollection<StringSlot> stringSlots)
    {
        if (value is null)
            return;

        var type = value.GetType();
        if (type == typeof(string))
            return;

        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(property => property.CanRead && property.CanWrite))
        {
            var propertyValue = property.GetValue(value);

            if (propertyValue is null)
                continue;

            if (propertyValue is string stringValue)
            {
                var sanitized = SanitizeString(stringValue);
                property.SetValue(value, sanitized);
                stringSlots.Add(StringSlot.ForProperty(value, property, sanitized));
                continue;
            }

            if (propertyValue is IList<string> stringList)
            {
                for (var i = 0; i < stringList.Count; i++)
                {
                    var sanitized = SanitizeString(stringList[i]);
                    stringList[i] = sanitized;
                    stringSlots.Add(StringSlot.ForStringListItem(stringList, i, sanitized));
                }

                continue;
            }

            if (propertyValue is IList list)
            {
                for (var i = 0; i < list.Count; i++)
                {
                    if (list[i] is string listString)
                    {
                        var sanitized = SanitizeString(listString);
                        list[i] = sanitized;
                        stringSlots.Add(StringSlot.ForListItem(list, i, sanitized));
                        continue;
                    }

                    SanitizeObjectGraph(list[i], stringSlots);
                }

                continue;
            }

            if (!property.PropertyType.IsPrimitive && property.PropertyType != typeof(decimal) && property.PropertyType != typeof(Guid))
                SanitizeObjectGraph(propertyValue, stringSlots);
        }
    }

    private static void TruncateStringSlots(IEnumerable<StringSlot> stringSlots, int maxTotalTextLength)
    {
        var slots = stringSlots
            .Where(slot => !string.IsNullOrEmpty(slot.Value))
            .OrderByDescending(slot => slot.Length)
            .ToList();

        var overflow = slots.Sum(slot => slot.Length) - maxTotalTextLength;
        if (overflow <= 0)
            return;

        foreach (var slot in slots)
        {
            if (overflow <= 0)
                break;

            var removableCharacters = Math.Max(0, slot.Length - 1);
            if (removableCharacters == 0)
                continue;

            var removeCount = Math.Min(removableCharacters, overflow);
            slot.Set(slot.Value[..(slot.Length - removeCount)]);
            overflow -= removeCount;
        }

        if (overflow <= 0)
            return;

        foreach (var slot in slots)
        {
            if (overflow <= 0)
                break;

            var removeCount = Math.Min(slot.Length, overflow);
            slot.Set(slot.Value[..Math.Max(0, slot.Length - removeCount)]);
            overflow -= removeCount;
        }
    }

    private static string SanitizeString(string value)
    {
        var stripped = Regex.Replace(value, "<[^>]+>", string.Empty);
        return WebUtility.HtmlEncode(stripped);
    }

    private static AIValidationResult<T> InvalidResult<T>(string error)
    {
        return new AIValidationResult<T>
        {
            IsValid = false,
            ValidationErrors = [error]
        };
    }

    private sealed class ValidationSummary
    {
        public ValidationSummary(int totalExpectedFields)
        {
            TotalExpectedFields = totalExpectedFields;
        }

        public int ValidFieldCount { get; private set; }
        public int TotalExpectedFields { get; }
        public List<string> Errors { get; } = [];

        public void AddRequired(FieldValidation validation)
        {
            if (validation.IsValid)
                ValidFieldCount++;
            else
                Errors.Add(validation.ErrorMessage);
        }

        public void AddOptional(FieldValidation validation)
        {
            if (!validation.IsValid)
                Errors.Add(validation.ErrorMessage);
        }
    }

    private sealed class FieldValidation
    {
        private FieldValidation(bool isValid, string errorMessage)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public bool IsValid { get; }
        public string ErrorMessage { get; }

        public static FieldValidation Valid()
        {
            return new FieldValidation(true, string.Empty);
        }

        public static FieldValidation Invalid(string errorMessage)
        {
            return new FieldValidation(false, errorMessage);
        }
    }

    private sealed class StringSlot
    {
        private readonly Action<string> _setter;

        private StringSlot(string value, Action<string> setter)
        {
            Value = value;
            _setter = setter;
        }

        public string Value { get; private set; }
        public int Length => Value.Length;

        public void Set(string value)
        {
            Value = value;
            _setter(value);
        }

        public static StringSlot ForProperty(object owner, PropertyInfo property, string initialValue)
        {
            return new StringSlot(initialValue, value => property.SetValue(owner, value));
        }

        public static StringSlot ForStringListItem(IList<string> list, int index, string initialValue)
        {
            return new StringSlot(initialValue, value => list[index] = value);
        }

        public static StringSlot ForListItem(IList list, int index, string initialValue)
        {
            return new StringSlot(initialValue, value => list[index] = value);
        }
    }
}
