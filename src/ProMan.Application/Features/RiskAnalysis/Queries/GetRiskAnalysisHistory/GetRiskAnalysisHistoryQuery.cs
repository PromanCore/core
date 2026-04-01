using MediatR;
using ProMan.Application.Features.RiskAnalysis.DTOs;

namespace ProMan.Application.Features.RiskAnalysis.Queries.GetRiskAnalysisHistory;

public class GetRiskAnalysisHistoryQuery : IRequest<RiskAnalysisHistoryResultDto>
{
    public Guid ProjectId { get; set; }
}
