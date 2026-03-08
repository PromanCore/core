using MediatR;
using ProMan.Application.Features.Projects.DTOs;

namespace ProMan.Application.Features.Projects.Commands.ArchiveProject;

public class ArchiveProjectCommand : IRequest<ProjectActionMessageDto>
{
    public Guid ProjectId { get; set; }
}
