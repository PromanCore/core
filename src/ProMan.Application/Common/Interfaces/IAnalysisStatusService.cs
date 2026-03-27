using ProMan.Domain.Enums;

namespace ProMan.Application.Common.Interfaces;

public interface IAnalysisStatusService
{
    Task<bool> IsAnalysisInProgressAsync(Guid projectId, AnalysisType type, Guid? memberId = null);
    Task<Guid> SetStatusInProgressAsync(Guid projectId, AnalysisType type, Guid? memberId = null);
    Task SetStatusCompletedAsync(Guid analysisId, string resultData, bool partialResponse, string? dataSourcesUsed);
    Task SetStatusFailedAsync(Guid analysisId);
    Task<int> GetNextVersionAsync(Guid projectId, AnalysisType type, Guid? memberId = null);
}
