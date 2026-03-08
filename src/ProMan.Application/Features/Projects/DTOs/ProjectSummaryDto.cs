namespace ProMan.Application.Features.Projects.DTOs;

public class ProjectSummaryDto
{
    public Guid Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ProjectType { get; set; }
    public string? IndustryDomain { get; set; }
    public int TeamMemberCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
