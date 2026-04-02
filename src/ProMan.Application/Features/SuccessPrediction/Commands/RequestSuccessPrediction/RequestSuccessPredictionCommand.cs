using MediatR;
using ProMan.Application.Features.SuccessPrediction.DTOs;

namespace ProMan.Application.Features.SuccessPrediction.Commands.RequestSuccessPrediction;

public class RequestSuccessPredictionCommand : IRequest<SuccessPredictionResponse>
{
    public Guid ProjectId { get; set; }
}
