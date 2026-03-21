using ProMan.Application.Features.RiskData.DTOs;

namespace ProMan.Application.Features.RiskData.Services;

public interface IRiskPreFillService
{
    Task<RiskPreFillSuggestionsDto> GetPreFillSuggestionsAsync(Guid projectId, CancellationToken cancellationToken = default);
}
