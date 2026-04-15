namespace ProMan.Application.Features.Dashboard.DTOs;

public class DashboardDto
{
    public ProjectOverviewDto ProjectOverview { get; set; } = new();
    public TeamSummaryDto TeamSummary { get; set; } = new();
    public TeamOptimizationStatusDto TeamOptimizationStatus { get; set; } = new();
    public RiskAnalysisStatusDto RiskAnalysisStatus { get; set; } = new();
    public SuccessPredictionStatusDto SuccessPredictionStatus { get; set; } = new();
    public ReportingSummaryDto ReportingSummary { get; set; } = new();
    public IReadOnlyList<RecentActivityItemDto> RecentActivity { get; set; } = [];
}

public class ProjectOverviewDto
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ProjectType { get; set; }
    public string? IndustryDomain { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? ExpectedEndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class TeamSummaryDto
{
    public int TotalMembers { get; set; }
    public IReadOnlyList<RoleDistributionItemDto> RoleDistribution { get; set; } = [];
    public IReadOnlyList<ExperienceLevelDistributionItemDto> ExperienceLevelDistribution { get; set; } = [];
    public IReadOnlyList<TopSkillItemDto> TopSkills { get; set; } = [];
}

public class RoleDistributionItemDto
{
    public string Role { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ExperienceLevelDistributionItemDto
{
    public string Level { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class TopSkillItemDto
{
    public string SkillName { get; set; } = string.Empty;
    public int MemberCount { get; set; }
}

public class TeamOptimizationStatusDto
{
    public string Status { get; set; } = "not_started";
    public DateTime? LatestAnalysisDate { get; set; }
    public int? LatestAnalysisVersion { get; set; }
    public Guid? LatestCompletedAnalysisId { get; set; }
    public int TotalAnalysesPerformed { get; set; }
    public LatestTeamHighlightsDto? LatestTeamHighlights { get; set; }
}

public class LatestTeamHighlightsDto
{
    public IReadOnlyList<string> TeamStrengths { get; set; } = [];
    public IReadOnlyList<string> TopGaps { get; set; } = [];
}

public class RiskAnalysisStatusDto
{
    public string Status { get; set; } = "not_started";
    public bool RiskDataEntered { get; set; }
    public DateTime? LatestAnalysisDate { get; set; }
    public int? LatestAnalysisVersion { get; set; }
    public int TotalAnalysesPerformed { get; set; }
    public LatestRiskHighlightsDto? LatestRiskHighlights { get; set; }
}

public class LatestRiskHighlightsDto
{
    public int? RiskHealthScore { get; set; }
    public int TotalRisksIdentified { get; set; }
    public RisksByLevelDto RisksByLevel { get; set; } = new();
    public IReadOnlyList<RiskHighlightItemDto> TopRisks { get; set; } = [];
}

public class RisksByLevelDto
{
    public int Critical { get; set; }
    public int High { get; set; }
    public int Medium { get; set; }
    public int Low { get; set; }
}

public class RiskHighlightItemDto
{
    public string Name { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
}

public class SuccessPredictionStatusDto
{
    public string Status { get; set; } = "not_started";
    public bool SuccessDataEntered { get; set; }
    public DateTime? LatestPredictionDate { get; set; }
    public int? LatestPredictionVersion { get; set; }
    public int TotalPredictionsPerformed { get; set; }
    public LatestPredictionHighlightsDto? LatestPredictionHighlights { get; set; }
}

public class LatestPredictionHighlightsDto
{
    public int? SuccessProbability { get; set; }
    public string? ConfidenceLevel { get; set; }
    public IReadOnlyList<string> TopSuccessFactors { get; set; } = [];
    public IReadOnlyList<string> TopRiskFactors { get; set; } = [];
    public SuccessPredictionDataSourcesSummaryDto DataSourcesUsed { get; set; } = new();
}

public class SuccessPredictionDataSourcesSummaryDto
{
    public bool TeamData { get; set; }
    public bool RiskData { get; set; }
}

public class ReportingSummaryDto
{
    public int TotalReportsGenerated { get; set; }
    public ReportsByTypeDto ReportsByType { get; set; } = new();
    public DateTime? LatestReportDate { get; set; }
}

public class ReportsByTypeDto
{
    public int IndividualMember { get; set; }
    public int TeamOptimization { get; set; }
    public int RiskAnalysis { get; set; }
    public int SuccessPrediction { get; set; }
    public int FullProjectSummary { get; set; }
}

public class RecentActivityItemDto
{
    public string ActivityType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
