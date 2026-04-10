using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class ExpectedKPIRepository : GenericRepository<ExpectedKPI>, IExpectedKPIRepository
{
    public ExpectedKPIRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task ReplaceAllForSuccessDataAsync(Guid successInputDataId, IEnumerable<ExpectedKPI> kpis, CancellationToken cancellationToken = default)
    {
        var existing = await DbSet.Where(k => k.SuccessInputDataId == successInputDataId).ToListAsync(cancellationToken);
        DbSet.RemoveRange(existing);
        await DbSet.AddRangeAsync(kpis, cancellationToken);
    }
}
