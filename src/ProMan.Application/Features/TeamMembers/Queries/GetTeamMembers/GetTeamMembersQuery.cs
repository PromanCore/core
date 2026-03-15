using MediatR;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Features.TeamMembers.Queries.GetTeamMembers;

public class GetTeamMembersQuery : IRequest<GetTeamMembersResult>
{
    public Guid ProjectId { get; set; }
}

public class GetTeamMembersResult
{
    public IReadOnlyList<TeamMemberSummaryDto> Items { get; set; } = Array.Empty<TeamMemberSummaryDto>();
    public int TotalCount { get; set; }
}
