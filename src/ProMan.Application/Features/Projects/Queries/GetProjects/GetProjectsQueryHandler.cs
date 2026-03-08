using System.Linq.Expressions;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Projects.Queries.GetProjects;

public class GetProjectsQueryHandler : IRequestHandler<GetProjectsQuery, GetProjectsResult>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectRepository _projectRepository;

    public GetProjectsQueryHandler(ICurrentUserService currentUserService, IProjectRepository projectRepository)
    {
        _currentUserService = currentUserService;
        _projectRepository = projectRepository;
    }

    public async Task<GetProjectsResult> Handle(GetProjectsQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var page = ParseOrDefault(request.Page, 1);
        var pageSize = ParseOrDefault(request.PageSize, 10);
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var statusFilter = ProjectContractMapper.TryParseProjectStatus(request.Status, out var parsedStatus)
            ? parsedStatus
            : (ProjectStatus?)null;

        Expression<Func<Project, ProjectSummaryProjection>> selector = project => new ProjectSummaryProjection
        {
            Id = project.Id,
            ProjectName = project.ProjectName,
            Status = project.Status,
            ProjectType = project.ProjectType,
            IndustryDomain = project.IndustryDomain,
            TeamMemberCount = project.TeamMemberCount,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };

        var (items, totalCount) = await _projectRepository.GetPagedByOwnerAsync(
            userId,
            statusFilter,
            search,
            page,
            pageSize,
            selector,
            cancellationToken);

        return new GetProjectsResult
        {
            Items = items
                .Select(item => new ProjectSummaryDto
                {
                    Id = item.Id,
                    ProjectName = item.ProjectName,
                    Status = ProjectContractMapper.ToContractValue(item.Status),
                    ProjectType = ProjectContractMapper.ToContractValue(item.ProjectType),
                    IndustryDomain = item.IndustryDomain,
                    TeamMemberCount = item.TeamMemberCount,
                    CreatedAt = item.CreatedAt,
                    UpdatedAt = item.UpdatedAt
                })
                .ToArray(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        };
    }

    private static int ParseOrDefault(string? rawValue, int defaultValue)
    {
        return int.TryParse(rawValue, out var parsedValue) ? parsedValue : defaultValue;
    }

    public class ProjectSummaryProjection
    {
        public Guid Id { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public ProjectStatus Status { get; set; }
        public ProjectType? ProjectType { get; set; }
        public string? IndustryDomain { get; set; }
        public int TeamMemberCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
