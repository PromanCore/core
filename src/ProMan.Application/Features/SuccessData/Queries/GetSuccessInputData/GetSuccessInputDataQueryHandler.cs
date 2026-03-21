using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.SuccessData.DTOs;
using ProMan.Application.Features.SuccessData.Services;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.SuccessData.Queries.GetSuccessInputData;

public class GetSuccessInputDataQueryHandler : IRequestHandler<GetSuccessInputDataQuery, GetSuccessInputDataResultDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ISuccessInputDataRepository _successInputDataRepository;
    private readonly ISuccessDataAvailabilityService _successDataAvailabilityService;

    public GetSuccessInputDataQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ISuccessInputDataRepository successInputDataRepository,
        ISuccessDataAvailabilityService successDataAvailabilityService)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _successInputDataRepository = successInputDataRepository;
        _successDataAvailabilityService = successDataAvailabilityService;
    }

    public async Task<GetSuccessInputDataResultDto> Handle(
        GetSuccessInputDataQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var availability = await _successDataAvailabilityService.GetAvailabilityAsync(request.ProjectId, cancellationToken);
        var successInputData = await _successInputDataRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);

        return new GetSuccessInputDataResultDto
        {
            Data = successInputData?.ToDto(),
            ReadyForPrediction = successInputData?.IsReadyForPrediction() ?? false,
            TeamDataAvailable = availability.TeamDataAvailable,
            RiskAnalysisAvailable = availability.RiskAnalysisAvailable
        };
    }
}
