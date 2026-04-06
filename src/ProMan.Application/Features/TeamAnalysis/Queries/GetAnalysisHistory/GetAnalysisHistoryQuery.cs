using MediatR;
using ProMan.Application.Features.TeamAnalysis.DTOs;

namespace ProMan.Application.Features.TeamAnalysis.Queries.GetAnalysisHistory;

public class GetAnalysisHistoryQuery : IRequest<AnalysisHistoryResultDto>
{
    public Guid ProjectId { get; set; }
    public string? AnalysisType { get; set; }
    public Guid? MemberId { get; set; }
}
