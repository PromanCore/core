using System.Linq.Expressions;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamMembers.Queries.GetTeamMembers;

public class GetTeamMembersQueryHandler : IRequestHandler<GetTeamMembersQuery, GetTeamMembersResult>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberRepository _teamMemberRepository;

    public GetTeamMembersQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberRepository teamMemberRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberRepository = teamMemberRepository;
    }

    public async Task<GetTeamMembersResult> Handle(GetTeamMembersQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        Expression<Func<TeamMember, TeamMemberSummaryProjection>> selector = member => new TeamMemberSummaryProjection
        {
            Id = member.Id,
            Name = member.Name,
            Role = member.Role,
            ExperienceLevel = member.ExperienceLevel,
            SkillsCount = member.Skills.Count(),
            CreatedAt = member.CreatedAt,
            UpdatedAt = member.UpdatedAt
        };

        var items = await _teamMemberRepository.GetProjectedByProjectAsync(request.ProjectId, selector, cancellationToken);

        return new GetTeamMembersResult
        {
            Items = items
                .Select(item => new TeamMemberSummaryDto
                {
                    Id = item.Id,
                    Name = item.Name,
                    Role = item.Role,
                    ExperienceLevel = TeamMembersContractMapper.ToContractValue(item.ExperienceLevel),
                    SkillsCount = item.SkillsCount,
                    CreatedAt = item.CreatedAt,
                    UpdatedAt = item.UpdatedAt
                })
                .ToArray(),
            TotalCount = items.Count
        };
    }

    public class TeamMemberSummaryProjection
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Role { get; set; }
        public ExperienceLevel? ExperienceLevel { get; set; }
        public int SkillsCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
