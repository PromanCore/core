namespace ProMan.Application.Features.TeamMembers.DTOs;

public class TeamMemberDetailsDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Role { get; set; }
    public string? ExperienceLevel { get; set; }
    public IReadOnlyList<TeamMemberSkillDto> Skills { get; set; } = Array.Empty<TeamMemberSkillDto>();
    public IReadOnlyList<TeamMemberFollowUpNoteDto> FollowUpNotes { get; set; } = Array.Empty<TeamMemberFollowUpNoteDto>();
    public TeamMemberLatestAnalysisDto? LatestAnalysis { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class TeamMemberFollowUpNoteDto
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class TeamMemberLatestAnalysisDto
{
    public Guid AnalysisId { get; set; }
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
}
