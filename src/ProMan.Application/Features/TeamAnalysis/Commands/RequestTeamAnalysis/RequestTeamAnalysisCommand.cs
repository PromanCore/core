using MediatR;
using ProMan.Application.Features.TeamAnalysis.DTOs;

namespace ProMan.Application.Features.TeamAnalysis.Commands.RequestTeamAnalysis;

public class RequestTeamAnalysisCommand : IRequest<TeamAnalysisResponse>
{
    public Guid ProjectId { get; set; }
}
