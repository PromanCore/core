using MediatR;
using ProMan.Application.Features.Projects.DTOs;

namespace ProMan.Application.Features.Projects.Commands.RestoreProject;

public class RestoreProjectCommand : IRequest<RestoredProjectDto>
{
    public Guid ProjectId { get; set; }
}
