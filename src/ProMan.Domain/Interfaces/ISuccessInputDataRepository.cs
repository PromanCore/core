using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface ISuccessInputDataRepository : IRepository<SuccessInputData>
{
    Task<SuccessInputData?> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<bool> ExistsForProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
