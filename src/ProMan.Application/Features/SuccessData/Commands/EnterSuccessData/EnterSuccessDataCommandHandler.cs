using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.SuccessData.DTOs;
using ProMan.Application.Features.SuccessData.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.SuccessData.Commands.EnterSuccessData;

public class EnterSuccessDataCommandHandler : IRequestHandler<EnterSuccessDataCommand, EnterSuccessDataResultDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ISuccessInputDataRepository _successInputDataRepository;
    private readonly ISuccessDataAvailabilityService _successDataAvailabilityService;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public EnterSuccessDataCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ISuccessInputDataRepository successInputDataRepository,
        ISuccessDataAvailabilityService successDataAvailabilityService,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _successInputDataRepository = successInputDataRepository;
        _successDataAvailabilityService = successDataAvailabilityService;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<EnterSuccessDataResultDto> Handle(
        EnterSuccessDataCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(
            request.ProjectId,
            userId,
            cancellationToken);

        var availability = await _successDataAvailabilityService.GetAvailabilityAsync(project.Id, cancellationToken);
        var existingSuccessData = await _successInputDataRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        if (existingSuccessData is not null)
        {
            return new EnterSuccessDataResultDto
            {
                Data = existingSuccessData.ToDto(),
                ExistingDataFound = true,
                TeamDataAvailable = availability.TeamDataAvailable,
                RiskAnalysisAvailable = availability.RiskAnalysisAvailable
            };
        }

        SuccessDataContractMapper.TryParseStakeholderInvolvement(
            request.PlanningIndicators?.StakeholderInvolvement,
            out var stakeholderInvolvement);
        SuccessDataContractMapper.TryParseRiskMitigationPlanning(
            request.ExecutionReadiness?.RiskMitigationPlanning,
            out var riskMitigationPlanning);
        SuccessDataContractMapper.TryParseHistoricalPerformance(
            request.PerformanceMetrics?.HistoricalPerformance,
            out var historicalPerformance);

        var successInputData = new SuccessInputData
        {
            ProjectId = project.Id,
            ProjectGoalsClarity = request.PlanningIndicators?.ProjectGoalsClarity
                                  ?? throw new ValidationException(SuccessDataContractMapper.RequiredPlanningIndicatorsMessage),
            RequirementsStability = request.PlanningIndicators?.RequirementsStability
                                    ?? throw new ValidationException(SuccessDataContractMapper.RequiredPlanningIndicatorsMessage),
            StakeholderInvolvement = stakeholderInvolvement,
            TeamCapabilityAlignment = request.ExecutionReadiness?.TeamCapabilityAlignment,
            ToolTechnologyReadiness = request.ExecutionReadiness?.ToolTechnologyReadiness,
            RiskMitigationPlanning = riskMitigationPlanning,
            HistoricalPerformance = historicalPerformance,
            QualityBenchmarks = request.PerformanceMetrics?.QualityBenchmarks,
            AdditionalContext = SuccessDataContractMapper.NormalizeOptionalString(request.AdditionalContext),
            ExpectedKPIs = (request.PerformanceMetrics?.ExpectedKPIs ?? [])
                .Select(kpi => new ExpectedKPI
                {
                    KpiName = SuccessDataContractMapper.NormalizeOptionalString(kpi.KpiName) ?? string.Empty,
                    TargetValue = SuccessDataContractMapper.NormalizeOptionalString(kpi.TargetValue),
                    Unit = SuccessDataContractMapper.NormalizeOptionalString(kpi.Unit)
                })
                .ToList()
        };

        await _successInputDataRepository.AddAsync(successInputData, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.SuccessDataEntered,
            $"Success data entered for project '{project.ProjectName}'.",
            userId,
            new
            {
                expectedKpiCount = successInputData.ExpectedKPIs.Count,
                stakeholderInvolvement = SuccessDataContractMapper.ToContractValue(successInputData.StakeholderInvolvement),
                historicalPerformance = SuccessDataContractMapper.ToContractValue(successInputData.HistoricalPerformance),
                hasAdditionalContext = !string.IsNullOrWhiteSpace(successInputData.AdditionalContext)
            });

        return new EnterSuccessDataResultDto
        {
            Data = successInputData.ToDto(),
            ExistingDataFound = false,
            TeamDataAvailable = availability.TeamDataAvailable,
            RiskAnalysisAvailable = availability.RiskAnalysisAvailable
        };
    }
}
