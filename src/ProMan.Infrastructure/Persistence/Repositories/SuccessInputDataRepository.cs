using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class SuccessInputDataRepository : GenericRepository<SuccessInputData>, ISuccessInputDataRepository
{
    public SuccessInputDataRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<SuccessInputData?> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(s => s.ExpectedKPIs)
            .FirstOrDefaultAsync(s => s.ProjectId == projectId, cancellationToken);
    }

    public async Task<bool> ExistsForProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AnyAsync(s => s.ProjectId == projectId, cancellationToken);
    }
}
