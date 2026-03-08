using ProMan.Domain.Entities;

namespace ProMan.Application.Features.Projects.Services;

public interface IProjectAuthorizationService
{
    Task<Project> ValidateOwnershipAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<Project> ValidateOwnershipAndNotArchivedAsync(Guid projectId, Guid userId,
        CancellationToken cancellationToken = default);
}
