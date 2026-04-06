using MediatR;
using ProMan.Application.Features.TeamAnalysis.DTOs;

namespace ProMan.Application.Features.TeamAnalysis.Queries.GetTeamAnalysisResult;

public class GetTeamAnalysisResultQuery : IRequest<TeamAnalysisResponse>
{
    public Guid ProjectId { get; set; }
    public string? AnalysisId { get; set; }
}
