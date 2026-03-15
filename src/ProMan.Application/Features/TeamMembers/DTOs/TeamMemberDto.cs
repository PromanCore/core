namespace ProMan.Application.Features.TeamMembers.DTOs;

public class TeamMemberDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Role { get; set; }
    public string? ExperienceLevel { get; set; }
    public IReadOnlyList<TeamMemberSkillDto> Skills { get; set; } = Array.Empty<TeamMemberSkillDto>();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
