using MediatR;
using ProMan.Application.Features.SuccessPrediction.DTOs;

namespace ProMan.Application.Features.SuccessPrediction.Queries.GetSuccessPredictionHistory;

public class GetSuccessPredictionHistoryQuery : IRequest<SuccessPredictionHistoryResultDto>
{
    public Guid ProjectId { get; set; }
}
