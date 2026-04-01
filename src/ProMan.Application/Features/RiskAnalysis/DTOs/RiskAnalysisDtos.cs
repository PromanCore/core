using System.Text.Json;
using ProMan.Application.Common.Models.AI;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Application.Features.Projects;

namespace ProMan.Application.Features.RiskAnalysis.DTOs;

public class RiskAnalysisResponse
{
    public Guid AnalysisId { get; set; }
    public IReadOnlyList<IdentifiedRiskDto> IdentifiedRisks { get; set; } = [];
    public int? OverallRiskHealthScore { get; set; }
    public IReadOnlyList<RiskPredictiveWarningDto> PredictiveWarnings { get; set; } = [];
    public RiskSummaryAndRecommendationsDto SummaryAndRecommendations { get; set; } = new();
    public RiskAnalysisDataSourcesUsedDto DataSourcesUsed { get; set; } = new();
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
    public bool PartialResponse { get; set; }
}

public class RiskAnalysisDataSourcesUsedDto
{
    public bool TeamDataIncluded { get; set; }
}

public class RiskAnalysisHistoryItemDto
{
    public Guid AnalysisId { get; set; }
    public int? RiskHealthScore { get; set; }
    public int? TotalRisksIdentified { get; set; }
    public string Status { get; set; } = string.Empty;
    public RiskAnalysisDataSourcesUsedDto DataSourcesUsed { get; set; } = new();
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
}

public class RiskAnalysisHistoryResultDto
{
    public IReadOnlyList<RiskAnalysisHistoryItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

internal static class RiskAnalysisResponseMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static RiskAnalysisResponse ToContractResponse(this AnalysisResult analysis, RiskAnalysisResponseDto payload)
    {
        return new RiskAnalysisResponse
        {
            AnalysisId = analysis.Id,
            IdentifiedRisks = payload.IdentifiedRisks,
            OverallRiskHealthScore = payload.OverallRiskHealthScore,
            PredictiveWarnings = payload.PredictiveWarnings,
            SummaryAndRecommendations = payload.SummaryAndRecommendations,
            DataSourcesUsed = ParseDataSources(analysis.DataSourcesUsed),
            Timestamp = analysis.UpdatedAt,
            Version = analysis.Version,
            PartialResponse = analysis.PartialResponse
        };
    }

    public static RiskAnalysisHistoryItemDto ToHistoryItem(this AnalysisResult analysis)
    {
        var (riskHealthScore, totalRisksIdentified) = ExtractHistorySummary(analysis);

        return new RiskAnalysisHistoryItemDto
        {
            AnalysisId = analysis.Id,
            RiskHealthScore = riskHealthScore,
            TotalRisksIdentified = totalRisksIdentified,
            Status = ProjectContractMapper.ToContractValue(analysis.Status),
            DataSourcesUsed = ParseDataSources(analysis.DataSourcesUsed),
            Timestamp = analysis.CreatedAt,
            Version = analysis.Version
        };
    }

    private static RiskAnalysisDataSourcesUsedDto ParseDataSources(string? dataSourcesUsed)
    {
        if (string.IsNullOrWhiteSpace(dataSourcesUsed))
            return new RiskAnalysisDataSourcesUsedDto();

        try
        {
            return JsonSerializer.Deserialize<RiskAnalysisDataSourcesUsedDto>(dataSourcesUsed, JsonOptions)
                   ?? new RiskAnalysisDataSourcesUsedDto();
        }
        catch (JsonException)
        {
            return new RiskAnalysisDataSourcesUsedDto();
        }
    }

    private static (int? RiskHealthScore, int? TotalRisksIdentified) ExtractHistorySummary(AnalysisResult analysis)
    {
        if (analysis.Status != AnalysisStatus.Completed || string.IsNullOrWhiteSpace(analysis.ResultData))
            return (null, null);

        try
        {
            using var document = JsonDocument.Parse(analysis.ResultData);
            var root = document.RootElement;

            int? riskHealthScore = null;
            if (TryGetPropertyIgnoreCase(root, "overallRiskHealthScore", out var scoreElement)
                && scoreElement.ValueKind == JsonValueKind.Number
                && scoreElement.TryGetInt32(out var score))
            {
                riskHealthScore = score;
            }

            int? totalRisksIdentified = null;
            if (TryGetPropertyIgnoreCase(root, "identifiedRisks", out var risksElement)
                && risksElement.ValueKind == JsonValueKind.Array)
            {
                totalRisksIdentified = risksElement.GetArrayLength();
            }

            return (riskHealthScore, totalRisksIdentified);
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
