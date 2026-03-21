using MediatR;
using ProMan.Application.Features.SuccessData.DTOs;

namespace ProMan.Application.Features.SuccessData.Queries.GetSuccessInputData;

public class GetSuccessInputDataQuery : IRequest<GetSuccessInputDataResultDto>
{
    public Guid ProjectId { get; set; }
}
