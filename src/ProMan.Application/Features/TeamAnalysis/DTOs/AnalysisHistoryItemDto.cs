namespace ProMan.Application.Features.TeamAnalysis.DTOs;

public class AnalysisHistoryItemDto
{
    public Guid AnalysisId { get; set; }
    public string AnalysisType { get; set; } = string.Empty;
    public string? MemberName { get; set; }
    public Guid? MemberId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
}

public class AnalysisHistoryResultDto
{
    public IReadOnlyList<AnalysisHistoryItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}
