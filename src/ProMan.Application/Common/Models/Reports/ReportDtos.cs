using System.Text.Json;

namespace ProMan.Application.Common.Models.Reports;

public class ReportHeaderDto
{
    public string ProjectName { get; set; } = string.Empty;
    public string? ProjectType { get; set; }
    public string? IndustryDomain { get; set; }
    public string ReportType { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public string GeneratedBy { get; set; } = string.Empty;
}

public class ReportRecommendationDto
{
    public string? Priority { get; set; }
    public string Recommendation { get; set; } = string.Empty;
    public string? ExpectedImpact { get; set; }
    public string? Category { get; set; }
}

public class ReportContentDto
{
    public string ReportType { get; set; } = string.Empty;
    public Guid? MemberId { get; set; }
    public string? MemberName { get; set; }
    public ReportHeaderDto Header { get; set; } = new();
    public JsonElement InputSummary { get; set; }
    public JsonElement AnalysisResults { get; set; }
    public IReadOnlyList<ReportRecommendationDto> Recommendations { get; set; } = [];
    public JsonElement Metadata { get; set; }
    public DateTime GeneratedAt { get; set; }
}

public class ReportResponseDto
{
    public Guid ReportId { get; set; }
    public string ReportType { get; set; } = string.Empty;
    public Guid? MemberId { get; set; }
    public string? MemberName { get; set; }
    public ReportHeaderDto Header { get; set; } = new();
    public JsonElement InputSummary { get; set; }
    public JsonElement AnalysisResults { get; set; }
    public IReadOnlyList<ReportRecommendationDto> Recommendations { get; set; } = [];
    public JsonElement Metadata { get; set; }
    public DateTime GeneratedAt { get; set; }
}

public class ReportHistoryItemDto
{
    public Guid ReportId { get; set; }
    public string ReportType { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public string? MemberName { get; set; }
}

public class ReportHistoryResultDto
{
    public IReadOnlyList<ReportHistoryItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class DeleteReportResultDto
{
    public string Message { get; set; } = string.Empty;
}

public class PdfExportResultDto
{
    public byte[] Content { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
}

public static class ReportJsonHelper
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public static JsonElement ToElement<T>(T value)
    {
        return JsonSerializer.SerializeToElement(value, JsonOptions);
    }

    public static JsonElement EmptyObject()
    {
        return ToElement(new { });
    }

    public static string SerializeContent(ReportContentDto content)
    {
        return JsonSerializer.Serialize(content, JsonOptions);
    }

    public static ReportContentDto DeserializeContent(string json)
    {
        return JsonSerializer.Deserialize<ReportContentDto>(json, JsonOptions)
               ?? throw new JsonException("Unable to deserialize report content.");
    }

    public static bool IsExportable(this ReportContentDto? content)
    {
        return content is not null
               && !string.IsNullOrWhiteSpace(content.ReportType)
               && !string.IsNullOrWhiteSpace(content.Header.ProjectName)
               && !string.IsNullOrWhiteSpace(content.Header.ReportType)
               && !string.IsNullOrWhiteSpace(content.Header.GeneratedBy)
               && content.Header.GeneratedAt != default
               && content.GeneratedAt != default
               && content.InputSummary.ValueKind is not JsonValueKind.Undefined and not JsonValueKind.Null
               && content.AnalysisResults.ValueKind is not JsonValueKind.Undefined and not JsonValueKind.Null
               && content.Metadata.ValueKind is not JsonValueKind.Undefined and not JsonValueKind.Null
               && content.Recommendations is not null;
    }

    public static ReportResponseDto ToResponse(this ReportContentDto content, Guid reportId, string reportType)
    {
        return new ReportResponseDto
        {
            ReportId = reportId,
            ReportType = string.IsNullOrWhiteSpace(content.ReportType) ? reportType : content.ReportType,
            MemberId = content.MemberId,
            MemberName = content.MemberName,
            Header = content.Header,
            InputSummary = content.InputSummary,
            AnalysisResults = content.AnalysisResults,
            Recommendations = content.Recommendations,
            Metadata = content.Metadata.ValueKind == JsonValueKind.Undefined ? EmptyObject() : content.Metadata,
            GeneratedAt = content.GeneratedAt
        };
    }
}
