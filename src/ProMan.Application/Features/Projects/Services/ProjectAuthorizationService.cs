using ProMan.Application.Common.Exceptions;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Projects.Services;

public class ProjectAuthorizationService : IProjectAuthorizationService
{
    private readonly IProjectRepository _projectRepository;

    public ProjectAuthorizationService(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Project> ValidateOwnershipAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetByIdAsync(projectId, cancellationToken);
        if (project is null)
            throw new NotFoundException("Project not found");

        if (project.OwnerId != userId)
            throw new ForbiddenException();

        return project;
    }

    public async Task<Project> ValidateOwnershipAndNotArchivedAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var project = await ValidateOwnershipAsync(projectId, userId, cancellationToken);

        if (project.Status == Domain.Enums.ProjectStatus.Archived || project.ArchivedAt.HasValue)
            throw new BadRequestException("Archived projects cannot be modified");

        return project;
    }
}
