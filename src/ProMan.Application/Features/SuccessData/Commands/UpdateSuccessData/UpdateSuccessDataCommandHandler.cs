using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.SuccessData.DTOs;
using ProMan.Application.Features.SuccessData.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.SuccessData.Commands.UpdateSuccessData;

public class UpdateSuccessDataCommandHandler : IRequestHandler<UpdateSuccessDataCommand, UpdateSuccessDataResultDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ISuccessInputDataRepository _successInputDataRepository;
    private readonly IExpectedKPIRepository _expectedKpiRepository;
    private readonly ISuccessDataAvailabilityService _successDataAvailabilityService;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateSuccessDataCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ISuccessInputDataRepository successInputDataRepository,
        IExpectedKPIRepository expectedKpiRepository,
        ISuccessDataAvailabilityService successDataAvailabilityService,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _successInputDataRepository = successInputDataRepository;
        _expectedKpiRepository = expectedKpiRepository;
        _successDataAvailabilityService = successDataAvailabilityService;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<UpdateSuccessDataResultDto> Handle(
        UpdateSuccessDataCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(
            request.ProjectId,
            userId,
            cancellationToken);
        var updatedFields = new List<string>();

        var successInputData = await _successInputDataRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        if (successInputData is null)
            throw new NotFoundException(SuccessDataContractMapper.NoSuccessDataFoundMessage);

        if (request.PlanningIndicators?.HasProjectGoalsClarity == true && request.PlanningIndicators.ProjectGoalsClarity.HasValue)
        {
            successInputData.ProjectGoalsClarity = request.PlanningIndicators.ProjectGoalsClarity.Value;
            updatedFields.Add("planningIndicators.projectGoalsClarity");
        }

        if (request.PlanningIndicators?.HasRequirementsStability == true && request.PlanningIndicators.RequirementsStability.HasValue)
        {
            successInputData.RequirementsStability = request.PlanningIndicators.RequirementsStability.Value;
            updatedFields.Add("planningIndicators.requirementsStability");
        }

        if (request.PlanningIndicators?.HasStakeholderInvolvement == true)
        {
            SuccessDataContractMapper.TryParseStakeholderInvolvement(
                request.PlanningIndicators.StakeholderInvolvement,
                out var stakeholderInvolvement);
            successInputData.StakeholderInvolvement = stakeholderInvolvement;
            updatedFields.Add("planningIndicators.stakeholderInvolvement");
        }

        if (request.ExecutionReadiness?.HasTeamCapabilityAlignment == true)
        {
            successInputData.TeamCapabilityAlignment = request.ExecutionReadiness.TeamCapabilityAlignment;
            updatedFields.Add("executionReadiness.teamCapabilityAlignment");
        }

        if (request.ExecutionReadiness?.HasToolTechnologyReadiness == true)
        {
            successInputData.ToolTechnologyReadiness = request.ExecutionReadiness.ToolTechnologyReadiness;
            updatedFields.Add("executionReadiness.toolTechnologyReadiness");
        }

        if (request.ExecutionReadiness?.HasRiskMitigationPlanning == true)
        {
            SuccessDataContractMapper.TryParseRiskMitigationPlanning(
                request.ExecutionReadiness.RiskMitigationPlanning,
                out var riskMitigationPlanning);
            successInputData.RiskMitigationPlanning = riskMitigationPlanning;
            updatedFields.Add("executionReadiness.riskMitigationPlanning");
        }

        if (request.PerformanceMetrics?.HasHistoricalPerformance == true)
        {
            SuccessDataContractMapper.TryParseHistoricalPerformance(
                request.PerformanceMetrics.HistoricalPerformance,
                out var historicalPerformance);
            successInputData.HistoricalPerformance = historicalPerformance;
            updatedFields.Add("performanceMetrics.historicalPerformance");
        }

        if (request.PerformanceMetrics?.HasQualityBenchmarks == true)
        {
            successInputData.QualityBenchmarks = request.PerformanceMetrics.QualityBenchmarks;
            updatedFields.Add("performanceMetrics.qualityBenchmarks");
        }

        if (request.PerformanceMetrics?.HasExpectedKpis == true)
        {
            var replacementKpis = (request.PerformanceMetrics.ExpectedKPIs ?? [])
                .Select(kpi => new ExpectedKPI
                {
                    SuccessInputDataId = successInputData.Id,
                    KpiName = SuccessDataContractMapper.NormalizeOptionalString(kpi.KpiName) ?? string.Empty,
                    TargetValue = SuccessDataContractMapper.NormalizeOptionalString(kpi.TargetValue),
                    Unit = SuccessDataContractMapper.NormalizeOptionalString(kpi.Unit)
                })
                .ToList();

            await _expectedKpiRepository.ReplaceAllForSuccessDataAsync(
                successInputData.Id,
                replacementKpis,
                cancellationToken);

            successInputData.ExpectedKPIs = replacementKpis;
            updatedFields.Add("performanceMetrics.expectedKpis");
        }

        if (request.HasAdditionalContext)
        {
            successInputData.AdditionalContext = SuccessDataContractMapper.NormalizeOptionalString(request.AdditionalContext);
            updatedFields.Add("additionalContext");
        }

        _successInputDataRepository.Update(successInputData);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ProMan.Domain.Enums.ActivityType.SuccessDataUpdated,
            $"Success data updated for project '{project.ProjectName}'.",
            userId,
            new
            {
                updatedFields,
                expectedKpiCount = successInputData.ExpectedKPIs.Count,
                historicalPerformance = SuccessDataContractMapper.ToContractValue(successInputData.HistoricalPerformance),
                hasAdditionalContext = !string.IsNullOrWhiteSpace(successInputData.AdditionalContext)
            });

        var availability = await _successDataAvailabilityService.GetAvailabilityAsync(project.Id, cancellationToken);

        return new UpdateSuccessDataResultDto
        {
            Data = successInputData.ToDto(),
            TeamDataAvailable = availability.TeamDataAvailable,
            RiskAnalysisAvailable = availability.RiskAnalysisAvailable
        };
    }
}
