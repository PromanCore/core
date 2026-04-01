using MediatR;
using ProMan.Application.Features.RiskAnalysis.DTOs;

namespace ProMan.Application.Features.RiskAnalysis.Commands.RequestRiskAnalysis;

public class RequestRiskAnalysisCommand : IRequest<RiskAnalysisResponse>
{
    public Guid ProjectId { get; set; }
}
