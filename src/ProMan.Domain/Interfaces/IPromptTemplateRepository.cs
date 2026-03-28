using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Interfaces;

public interface IPromptTemplateRepository : IRepository<PromptTemplate>
{
    Task<PromptTemplate?> GetActiveByTypeAsync(AnalysisType templateType, CancellationToken cancellationToken = default);
}
