using MediatR;
using ProMan.Application.Features.SuccessPrediction.DTOs;

namespace ProMan.Application.Features.SuccessPrediction.Queries.GetSuccessPredictionResult;

public class GetSuccessPredictionResultQuery : IRequest<SuccessPredictionResponse>
{
    public Guid ProjectId { get; set; }
    public Guid? PredictionId { get; set; }
}
