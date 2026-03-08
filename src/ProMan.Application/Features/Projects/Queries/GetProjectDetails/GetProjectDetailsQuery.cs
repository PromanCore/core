using MediatR;
using ProMan.Application.Features.Projects.DTOs;

namespace ProMan.Application.Features.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQuery : IRequest<ProjectDetailsDto>
{
    public Guid ProjectId { get; set; }
}
