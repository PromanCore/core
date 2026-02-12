using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class Project : BaseEntity
{
    public Guid OwnerId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ProjectType? ProjectType { get; set; }
    public string? IndustryDomain { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? ExpectedEndDate { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public int TeamMemberCount { get; set; }
    public DateTime? ArchivedAt { get; set; }

    public User Owner { get; set; } = null!;
    public ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();
    public RiskInputData? RiskInputData { get; set; }
    public SuccessInputData? SuccessInputData { get; set; }
    public ICollection<AnalysisResult> AnalysisResults { get; set; } = new List<AnalysisResult>();
    public ICollection<Report> Reports { get; set; } = new List<Report>();
    public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
}
