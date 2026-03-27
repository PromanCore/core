using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Interfaces;

public interface IAnalysisResultRepository : IRepository<AnalysisResult>
{
    Task<AnalysisResult?> GetLatestAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null,
        CancellationToken cancellationToken = default);
    Task<AnalysisResult?> GetLatestCompletedAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnalysisResult>> GetHistoryByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnalysisResult>> GetHistoryByProjectAsync(
        Guid projectId,
        IReadOnlyCollection<AnalysisType> analysisTypes,
        AnalysisType? analysisType = null,
        Guid? memberId = null,
        CancellationToken cancellationToken = default);
    Task<AnalysisResult?> GetInProgressAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null, CancellationToken cancellationToken = default);
    Task<int> GetNextVersionAsync(Guid projectId, AnalysisType analysisType, Guid? memberId = null, CancellationToken cancellationToken = default);
}
