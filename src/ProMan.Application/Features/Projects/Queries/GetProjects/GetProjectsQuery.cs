using MediatR;
using ProMan.Application.Features.Projects.DTOs;

namespace ProMan.Application.Features.Projects.Queries.GetProjects;

public class GetProjectsQuery : IRequest<GetProjectsResult>
{
    public string? Page { get; set; }
    public string? PageSize { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
}

public class GetProjectsResult
{
    public IReadOnlyList<ProjectSummaryDto> Items { get; set; } = Array.Empty<ProjectSummaryDto>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
