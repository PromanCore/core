using MediatR;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Features.TeamMembers.Queries.GetTeamMemberDetails;

public class GetTeamMemberDetailsQuery : IRequest<TeamMemberDetailsDto>
{
    public Guid ProjectId { get; set; }
    public Guid MemberId { get; set; }
}
