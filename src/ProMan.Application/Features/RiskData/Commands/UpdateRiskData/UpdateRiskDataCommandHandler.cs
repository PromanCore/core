using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.RiskData.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.RiskData.Commands.UpdateRiskData;

public class UpdateRiskDataCommandHandler : IRequestHandler<UpdateRiskDataCommand, RiskInputDataDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IRiskInputDataRepository _riskInputDataRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRiskDataCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IRiskInputDataRepository riskInputDataRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _riskInputDataRepository = riskInputDataRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<RiskInputDataDto> Handle(UpdateRiskDataCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAndNotArchivedAsync(
            request.ProjectId,
            userId,
            cancellationToken);
        var updatedFields = new List<string>();

        var riskInputData = await _riskInputDataRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
        if (riskInputData is null)
            throw new NotFoundException(RiskDataContractMapper.NoRiskDataFoundMessage);

        if (request.ProjectCharacteristics?.HasProjectType == true)
        {
            RiskDataContractMapper.TryParseProjectType(request.ProjectCharacteristics.ProjectType, out var projectType);
            riskInputData.ProjectType = projectType;
            updatedFields.Add("projectCharacteristics.projectType");
        }

        if (request.ProjectCharacteristics?.HasProjectSize == true)
        {
            RiskDataContractMapper.TryParseProjectSize(request.ProjectCharacteristics.ProjectSize, out var projectSize);
            if (projectSize.HasValue)
            {
                riskInputData.ProjectSize = projectSize.Value;
                updatedFields.Add("projectCharacteristics.projectSize");
            }
        }

        if (request.ProjectCharacteristics?.HasIndustryDomain == true)
        {
            riskInputData.IndustryDomain = RiskDataContractMapper.NormalizeOptionalString(
                request.ProjectCharacteristics.IndustryDomain);
            updatedFields.Add("projectCharacteristics.industryDomain");
        }

        if (request.ProjectConstraints?.HasBudgetRange == true)
        {
            RiskDataContractMapper.TryParseBudgetRange(request.ProjectConstraints.BudgetRange, out var budgetRange);
            riskInputData.BudgetRange = budgetRange;
            updatedFields.Add("projectConstraints.budgetRange");
        }

        if (request.ProjectConstraints?.HasTimelineDuration == true)
        {
            RiskDataContractMapper.TryParseTimelineDuration(request.ProjectConstraints.TimelineDuration, out var timelineDuration);
            riskInputData.TimelineDuration = timelineDuration;
            updatedFields.Add("projectConstraints.timelineDuration");
        }

        if (request.ProjectConstraints?.HasResourceAvailability == true)
        {
            RiskDataContractMapper.TryParseResourceAvailability(
                request.ProjectConstraints.ResourceAvailability,
                out var resourceAvailability);
            riskInputData.ResourceAvailability = resourceAvailability;
            updatedFields.Add("projectConstraints.resourceAvailability");
        }

        if (request.OperationalFactors?.HasTeamExperienceLevel == true)
        {
            RiskDataContractMapper.TryParseTeamExperienceLevel(
                request.OperationalFactors.TeamExperienceLevel,
                out var teamExperienceLevel);
            riskInputData.TeamExperienceLevel = teamExperienceLevel;
            updatedFields.Add("operationalFactors.teamExperienceLevel");
        }

        if (request.OperationalFactors?.HasTechnologyComplexity == true)
        {
            RiskDataContractMapper.TryParseTechnologyComplexity(
                request.OperationalFactors.TechnologyComplexity,
                out var technologyComplexity);
            riskInputData.TechnologyComplexity = technologyComplexity;
            updatedFields.Add("operationalFactors.technologyComplexity");
        }

        if (request.OperationalFactors?.ExternalDependencies?.HasCount == true)
        {
            riskInputData.ExternalDependenciesCount = request.OperationalFactors.ExternalDependencies.Count;
            updatedFields.Add("operationalFactors.externalDependencies.count");
        }

        if (request.OperationalFactors?.ExternalDependencies?.HasDescription == true)
        {
            riskInputData.ExternalDependenciesDescription = RiskDataContractMapper.NormalizeOptionalString(
                request.OperationalFactors.ExternalDependencies.Description);
            updatedFields.Add("operationalFactors.externalDependencies.description");
        }

        if (request.HasAdditionalContext)
        {
            riskInputData.AdditionalContext = RiskDataContractMapper.NormalizeOptionalString(request.AdditionalContext);
            updatedFields.Add("additionalContext");
        }

        _riskInputDataRepository.Update(riskInputData);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            project.Id,
            ActivityType.RiskDataUpdated,
            $"Risk data updated for project '{project.ProjectName}'.",
            userId,
            new
            {
                updatedFields,
                projectType = RiskDataContractMapper.ToContractValue(riskInputData.ProjectType),
                projectSize = RiskDataContractMapper.ToContractValue(riskInputData.ProjectSize),
                hasAdditionalContext = !string.IsNullOrWhiteSpace(riskInputData.AdditionalContext)
            });

        return riskInputData.ToDto();
    }
}
