using MediatR;
using ProMan.Application.Features.TeamAnalysis.DTOs;

namespace ProMan.Application.Features.TeamAnalysis.Commands.RequestIndividualAnalysis;

public class RequestIndividualAnalysisCommand : IRequest<IndividualAnalysisResponse>
{
    public Guid ProjectId { get; set; }
    public Guid MemberId { get; set; }
}
