using MediatR;
using ProMan.Application.Features.Projects.DTOs;

namespace ProMan.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommand : IRequest<ProjectDto>
{
    public string? ProjectName { get; set; }
    public string? Description { get; set; }
    public string? ProjectType { get; set; }
    public string? IndustryDomain { get; set; }
    public string? StartDate { get; set; }
    public string? ExpectedEndDate { get; set; }
}
