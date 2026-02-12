using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class TeamMember : BaseEntity
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Role { get; set; }
    public ExperienceLevel? ExperienceLevel { get; set; }

    public Project Project { get; set; } = null!;
    public ICollection<Skill> Skills { get; set; } = new List<Skill>();
    public ICollection<FollowUpNote> FollowUpNotes { get; set; } = new List<FollowUpNote>();
    public ICollection<AnalysisResult> AnalysisResults { get; set; } = new List<AnalysisResult>();
    public ICollection<Report> Reports { get; set; } = new List<Report>();
}
