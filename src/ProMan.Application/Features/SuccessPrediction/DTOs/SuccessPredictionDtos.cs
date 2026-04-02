using System.Text.Json;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Application.Features.SuccessPrediction.DTOs;

public class SuccessPredictionResponse
{
    public Guid PredictionId { get; set; }
    public int? SuccessProbability { get; set; }
    public string? ConfidenceLevel { get; set; }
    public IReadOnlyList<SuccessFactorDto> KeySuccessFactors { get; set; } = [];
    public IReadOnlyList<SuccessFactorDto> KeyRiskFactors { get; set; } = [];
    public IReadOnlyList<SuccessImprovementRecommendationDto> ImprovementRecommendations { get; set; } = [];
    public SuccessExpectedDeliveryConfidenceDto ExpectedDeliveryConfidence { get; set; } = new();
    public string? Summary { get; set; }
    public SuccessPredictionDataSourcesUsedDto DataSourcesUsed { get; set; } = new();
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
    public bool PartialResponse { get; set; }
}

public class SuccessPredictionDataSourcesUsedDto
{
    public bool TeamData { get; set; }
    public bool RiskData { get; set; }
}

public class SuccessPredictionHistoryItemDto
{
    public Guid PredictionId { get; set; }
    public int? SuccessProbability { get; set; }
    public string? ConfidenceLevel { get; set; }
    public string Status { get; set; } = string.Empty;
    public SuccessPredictionDataSourcesUsedDto DataSourcesUsed { get; set; } = new();
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
}

public class SuccessPredictionHistoryResultDto
{
    public IReadOnlyList<SuccessPredictionHistoryItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

internal static class SuccessPredictionResponseMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static SuccessPredictionResponse ToContractResponse(
        this AnalysisResult analysis,
        SuccessPredictionResponseDto payload)
    {
        return new SuccessPredictionResponse
        {
            PredictionId = analysis.Id,
            SuccessProbability = payload.SuccessProbability,
            ConfidenceLevel = payload.ConfidenceLevel,
            KeySuccessFactors = payload.KeySuccessFactors,
            KeyRiskFactors = payload.KeyRiskFactors,
            ImprovementRecommendations = payload.ImprovementRecommendations,
            ExpectedDeliveryConfidence = payload.ExpectedDeliveryConfidence,
            Summary = payload.Summary,
            DataSourcesUsed = ParseDataSources(analysis.DataSourcesUsed),
            Timestamp = analysis.UpdatedAt,
            Version = analysis.Version,
            PartialResponse = analysis.PartialResponse
        };
    }

    public static SuccessPredictionHistoryItemDto ToHistoryItem(this AnalysisResult analysis)
    {
        var (successProbability, confidenceLevel) = ExtractHistorySummary(analysis);

        return new SuccessPredictionHistoryItemDto
        {
            PredictionId = analysis.Id,
            SuccessProbability = successProbability,
            ConfidenceLevel = confidenceLevel,
            Status = ProjectContractMapper.ToContractValue(analysis.Status),
            DataSourcesUsed = ParseDataSources(analysis.DataSourcesUsed),
            Timestamp = analysis.CreatedAt,
            Version = analysis.Version
        };
    }

    private static SuccessPredictionDataSourcesUsedDto ParseDataSources(string? dataSourcesUsed)
    {
        if (string.IsNullOrWhiteSpace(dataSourcesUsed))
            return new SuccessPredictionDataSourcesUsedDto();

        try
        {
            return JsonSerializer.Deserialize<SuccessPredictionDataSourcesUsedDto>(dataSourcesUsed, JsonOptions)
                   ?? new SuccessPredictionDataSourcesUsedDto();
        }
        catch (JsonException)
        {
            return new SuccessPredictionDataSourcesUsedDto();
        }
    }

    private static (int? SuccessProbability, string? ConfidenceLevel) ExtractHistorySummary(AnalysisResult analysis)
    {
        if (analysis.Status != AnalysisStatus.Completed || string.IsNullOrWhiteSpace(analysis.ResultData))
            return (null, null);

        try
        {
            using var document = JsonDocument.Parse(analysis.ResultData);
            var root = document.RootElement;

            int? successProbability = null;
            if (TryGetPropertyIgnoreCase(root, "successProbability", out var probabilityElement)
                && probabilityElement.ValueKind == JsonValueKind.Number
                && probabilityElement.TryGetInt32(out var probability))
            {
                successProbability = probability;
            }

            string? confidenceLevel = null;
            if (TryGetPropertyIgnoreCase(root, "confidenceLevel", out var confidenceElement)
                && confidenceElement.ValueKind == JsonValueKind.String)
            {
                confidenceLevel = confidenceElement.GetString();
            }

            return (successProbability, confidenceLevel);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }

    private static bool TryGetPropertyIgnoreCase(
        JsonElement element,
        string propertyName,
        out JsonElement propertyValue)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    propertyValue = property.Value;
                    return true;
                }
            }
        }

        propertyValue = default;
        return false;
    }
}
