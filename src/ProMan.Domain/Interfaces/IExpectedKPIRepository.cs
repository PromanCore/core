using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface IExpectedKPIRepository : IRepository<ExpectedKPI>
{
    Task ReplaceAllForSuccessDataAsync(Guid successInputDataId, IEnumerable<ExpectedKPI> kpis, CancellationToken cancellationToken = default);
}
