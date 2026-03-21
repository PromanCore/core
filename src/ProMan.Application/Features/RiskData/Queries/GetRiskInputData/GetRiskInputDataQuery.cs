using MediatR;
using ProMan.Application.Features.RiskData.DTOs;

namespace ProMan.Application.Features.RiskData.Queries.GetRiskInputData;

public class GetRiskInputDataQuery : IRequest<GetRiskInputDataResultDto>
{
    public Guid ProjectId { get; set; }
}
