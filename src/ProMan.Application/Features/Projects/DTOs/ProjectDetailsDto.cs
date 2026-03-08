namespace ProMan.Application.Features.Projects.DTOs;

public class ProjectDetailsDto
{
    public ProjectDetailsProjectDto Project { get; set; } = new();
    public ProjectTeamSummaryDto TeamSummary { get; set; } = new();
    public ProjectModuleStatusesDto ModuleStatuses { get; set; } = new();
    public int ReportCount { get; set; }
}

public class ProjectDetailsProjectDto
{
    public Guid Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ProjectType { get; set; }
    public string? IndustryDomain { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? ExpectedEndDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ProjectTeamSummaryDto
{
    public int MemberCount { get; set; }
}

public class ProjectModuleStatusesDto
{
    public ProjectModuleStatusDto TeamOptimization { get; set; } = new();
    public ProjectModuleStatusDto RiskAnalysis { get; set; } = new();
    public ProjectModuleStatusDto SuccessPrediction { get; set; } = new();
}

public class ProjectModuleStatusDto
{
    public string Status { get; set; } = string.Empty;
    public DateTime? LatestAnalysisTimestamp { get; set; }
}
