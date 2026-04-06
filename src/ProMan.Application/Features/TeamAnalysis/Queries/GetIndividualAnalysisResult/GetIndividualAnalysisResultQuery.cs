using MediatR;
using ProMan.Application.Features.TeamAnalysis.DTOs;

namespace ProMan.Application.Features.TeamAnalysis.Queries.GetIndividualAnalysisResult;

public class GetIndividualAnalysisResultQuery : IRequest<IndividualAnalysisResponse>
{
    public Guid ProjectId { get; set; }
    public Guid MemberId { get; set; }
    public string? AnalysisId { get; set; }
}
