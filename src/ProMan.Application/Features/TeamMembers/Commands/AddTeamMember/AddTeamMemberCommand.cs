using MediatR;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;

public class AddTeamMemberCommand : IRequest<TeamMemberDto>
{
    public Guid ProjectId { get; set; }
    public string? Name { get; set; }
    public string? Role { get; set; }
    public string? ExperienceLevel { get; set; }
    public List<TeamMemberSkillInput>? Skills { get; set; }
}
