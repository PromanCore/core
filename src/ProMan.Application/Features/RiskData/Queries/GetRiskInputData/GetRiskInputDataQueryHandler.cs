using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.RiskData.DTOs;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.RiskData.Queries.GetRiskInputData;

public class GetRiskInputDataQueryHandler : IRequestHandler<GetRiskInputDataQuery, GetRiskInputDataResultDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IRiskInputDataRepository _riskInputDataRepository;

    public GetRiskInputDataQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IRiskInputDataRepository riskInputDataRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _riskInputDataRepository = riskInputDataRepository;
    }

    public async Task<GetRiskInputDataResultDto> Handle(GetRiskInputDataQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var riskInputData = await _riskInputDataRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
        if (riskInputData is null)
        {
            return new GetRiskInputDataResultDto
            {
                Data = null,
                ReadyForAnalysis = false
            };
        }

        return new GetRiskInputDataResultDto
        {
            Data = riskInputData.ToDto(),
            ReadyForAnalysis = riskInputData.IsReadyForAnalysis()
        };
    }
}
