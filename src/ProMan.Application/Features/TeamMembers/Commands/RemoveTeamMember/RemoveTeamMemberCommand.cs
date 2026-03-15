using MediatR;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Features.TeamMembers.Commands.RemoveTeamMember;

public class RemoveTeamMemberCommand : IRequest<TeamMemberActionMessageDto>
{
    public Guid ProjectId { get; set; }
    public Guid MemberId { get; set; }
}
