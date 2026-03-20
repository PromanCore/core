using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface IRiskInputDataRepository : IRepository<RiskInputData>
{
    Task<RiskInputData?> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<bool> ExistsForProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
