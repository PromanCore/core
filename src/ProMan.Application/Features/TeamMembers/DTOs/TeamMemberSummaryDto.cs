namespace ProMan.Application.Features.TeamMembers.DTOs;

public class TeamMemberSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Role { get; set; }
    public string? ExperienceLevel { get; set; }
    public int SkillsCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
