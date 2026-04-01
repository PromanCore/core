using MediatR;
using ProMan.Application.Features.RiskAnalysis.DTOs;

namespace ProMan.Application.Features.RiskAnalysis.Queries.GetRiskAnalysisResult;

public class GetRiskAnalysisResultQuery : IRequest<RiskAnalysisResponse>
{
    public Guid ProjectId { get; set; }
    public Guid? AnalysisId { get; set; }
}
