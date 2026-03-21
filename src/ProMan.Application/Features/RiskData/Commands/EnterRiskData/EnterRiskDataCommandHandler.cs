using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.RiskData.DTOs;
using ProMan.Application.Features.RiskData.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.RiskData.Commands.EnterRiskData;

public class EnterRiskDataCommandHandler : IRequestHandler<EnterRiskDataCommand, EnterRiskDataResultDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IRiskInputDataRepository _riskInputDataRepository;
    private readonly IRiskPreFillService _riskPreFillService;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public EnterRiskDataCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IRiskInputDataRepository riskInputDataRepository,
        IRiskPreFillService riskPreFillService,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _riskInputDataRepository = riskInputDataRepository;
        _riskPreFillService = riskPreFillService;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<EnterRiskDataResultDto> Handle(EnterRiskDataCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(
            request.ProjectId,
            userId,
            cancellationToken);

        var existingRiskData = await _riskInputDataRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
        if (existingRiskData is not null)
        {
            return new EnterRiskDataResultDto
            {
                Data = existingRiskData.ToDto(),
                ExistingDataFound = true
            };
        }

        RiskDataContractMapper.TryParseProjectType(request.ProjectCharacteristics?.ProjectType, out var projectType);
        RiskDataContractMapper.TryParseProjectSize(request.ProjectCharacteristics?.ProjectSize, out var projectSize);
        RiskDataContractMapper.TryParseBudgetRange(request.ProjectConstraints?.BudgetRange, out var budgetRange);
        RiskDataContractMapper.TryParseTimelineDuration(request.ProjectConstraints?.TimelineDuration, out var timelineDuration);
        RiskDataContractMapper.TryParseResourceAvailability(request.ProjectConstraints?.ResourceAvailability, out var resourceAvailability);
        RiskDataContractMapper.TryParseTeamExperienceLevel(request.OperationalFactors?.TeamExperienceLevel, out var teamExperienceLevel);
        RiskDataContractMapper.TryParseTechnologyComplexity(request.OperationalFactors?.TechnologyComplexity, out var technologyComplexity);

        var riskInputData = new RiskInputData
        {
            ProjectId = request.ProjectId,
            ProjectType = projectType,
            ProjectSize = projectSize ?? throw new ValidationException(RiskDataContractMapper.ProjectSizeRequiredMessage),
            IndustryDomain = RiskDataContractMapper.NormalizeOptionalString(request.ProjectCharacteristics?.IndustryDomain),
            BudgetRange = budgetRange,
            TimelineDuration = timelineDuration,
            ResourceAvailability = resourceAvailability,
            TeamExperienceLevel = teamExperienceLevel,
            TechnologyComplexity = technologyComplexity,
            ExternalDependenciesCount = request.OperationalFactors?.ExternalDependencies?.Count,
            ExternalDependenciesDescription = RiskDataContractMapper.NormalizeOptionalString(
                request.OperationalFactors?.ExternalDependencies?.Description),
            AdditionalContext = RiskDataContractMapper.NormalizeOptionalString(request.AdditionalContext)
        };

        await _riskInputDataRepository.AddAsync(riskInputData, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.RiskDataEntered,
            $"Risk data entered for project '{project.ProjectName}'.",
            userId,
            new
            {
                projectType = RiskDataContractMapper.ToContractValue(riskInputData.ProjectType),
                projectSize = RiskDataContractMapper.ToContractValue(riskInputData.ProjectSize),
                budgetRange = RiskDataContractMapper.ToContractValue(riskInputData.BudgetRange),
                timelineDuration = RiskDataContractMapper.ToContractValue(riskInputData.TimelineDuration),
                hasAdditionalContext = !string.IsNullOrWhiteSpace(riskInputData.AdditionalContext)
            });

        var preFillSuggestions = await _riskPreFillService.GetPreFillSuggestionsAsync(project.Id, cancellationToken);

        return new EnterRiskDataResultDto
        {
            Data = riskInputData.ToDto(),
            ExistingDataFound = false,
            PreFillSuggestions = preFillSuggestions
        };
    }
}
