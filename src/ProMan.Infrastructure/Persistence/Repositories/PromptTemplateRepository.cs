using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class PromptTemplateRepository : GenericRepository<PromptTemplate>, IPromptTemplateRepository
{
    public PromptTemplateRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PromptTemplate?> GetActiveByTypeAsync(AnalysisType templateType, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(pt => pt.TemplateType == templateType && pt.IsActive)
            .OrderByDescending(pt => pt.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
