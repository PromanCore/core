using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.RiskAnalysis.DTOs;
using ProMan.Application.Features.RiskData;
using ProMan.Application.Features.RiskData.DTOs;
using ProMan.Application.Features.TeamMembers;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.RiskAnalysis.Commands.RequestRiskAnalysis;

public class RequestRiskAnalysisCommandHandler : IRequestHandler<RequestRiskAnalysisCommand, RiskAnalysisResponse>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IRiskInputDataRepository _riskInputDataRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IAnalysisStatusService _analysisStatusService;
    private readonly IPromptTemplateEngine _promptTemplateEngine;
    private readonly IAIApiClient _aiApiClient;
    private readonly IAIResponseValidator _aiResponseValidator;
    private readonly IAnalysisResultRepository _analysisResultRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public RequestRiskAnalysisCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IRiskInputDataRepository riskInputDataRepository,
        ITeamMemberRepository teamMemberRepository,
        IAnalysisStatusService analysisStatusService,
        IPromptTemplateEngine promptTemplateEngine,
        IAIApiClient aiApiClient,
        IAIResponseValidator aiResponseValidator,
        IAnalysisResultRepository analysisResultRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _riskInputDataRepository = riskInputDataRepository;
        _teamMemberRepository = teamMemberRepository;
        _analysisStatusService = analysisStatusService;
        _promptTemplateEngine = promptTemplateEngine;
        _aiApiClient = aiApiClient;
        _aiResponseValidator = aiResponseValidator;
        _analysisResultRepository = analysisResultRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<RiskAnalysisResponse> Handle(RequestRiskAnalysisCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        if (await _analysisStatusService.IsAnalysisInProgressAsync(request.ProjectId, AnalysisType.Risk))
            throw new ConflictException(RiskAnalysisContractMapper.AnalysisInProgressMessage);

        var riskInputData = await _riskInputDataRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
        if (riskInputData is null)
            throw new BadRequestException(RiskAnalysisContractMapper.NoRiskDataMessage);

        if (!riskInputData.IsReadyForAnalysis())
            throw new BadRequestException(RiskAnalysisContractMapper.InsufficientRiskDataMessage);

        Guid analysisId;
        try
        {
            analysisId = await _analysisStatusService.SetStatusInProgressAsync(request.ProjectId, AnalysisType.Risk);
        }
        catch (ConflictException)
        {
            throw new ConflictException(RiskAnalysisContractMapper.AnalysisInProgressMessage);
        }

        try
        {
            var teamMembers = await _teamMemberRepository.GetAllByProjectAsync(request.ProjectId, cancellationToken);
            var teamContext = BuildTeamContext(teamMembers);
            var dataSourcesUsed = JsonSerializer.Serialize(new
            {
                teamDataIncluded = teamContext is not null
            });

            var variables = new Dictionary<string, object>
            {
                ["riskInputData"] = BuildRiskInputPayload(riskInputData),
                ["projectContext"] = new
                {
                    projectName = project.ProjectName,
                    projectType = ProjectContractMapper.ToContractValue(project.ProjectType),
                    industryDomain = project.IndustryDomain,
                    description = project.Description,
                    startDate = project.StartDate?.ToString("yyyy-MM-dd"),
                    expectedEndDate = project.ExpectedEndDate?.ToString("yyyy-MM-dd")
                },
                ["teamContext"] = teamContext!
            };

            var expectedFormat = AIResponseSchemas.GetSchemaInstruction(AnalysisType.Risk);
            var prompt = await _promptTemplateEngine.BuildPromptAsync(AnalysisType.Risk, variables);
            var aiResponse = await _aiApiClient.SendPromptAsync(prompt, expectedFormat);
            var validationResult = _aiResponseValidator.ValidateAndParse<RiskAnalysisResponseDto>(
                aiResponse.RawResponse,
                AnalysisType.Risk);

            if (!validationResult.IsValid || validationResult.ParsedResult is null)
                throw new AIInvalidResponseException();

            var resultJson = JsonSerializer.Serialize(validationResult.ParsedResult);
            await _analysisStatusService.SetStatusCompletedAsync(
                analysisId,
                resultJson,
                validationResult.IsPartialResponse,
                dataSourcesUsed);

            var analysis = await _analysisResultRepository.GetByIdAsync(analysisId, cancellationToken)
                ?? throw new NotFoundException("Analysis result not found");

            await _activityLogService.LogActivityAsync(
                project.Id,
                ActivityType.RiskAnalysisCompleted,
                $"Risk analysis v{analysis.Version} completed.",
                userId,
                new
                {
                    version = analysis.Version,
                    teamDataIncluded = teamContext is not null,
                    partialResponse = validationResult.IsPartialResponse
                });

            return analysis.ToContractResponse(validationResult.ParsedResult);
        }
        catch (Exception exception)
        {
            await _analysisStatusService.SetStatusFailedAsync(analysisId);

            await _activityLogService.LogActivityAsync(
                project.Id,
                ActivityType.RiskAnalysisFailed,
                "Risk analysis failed.",
                userId,
                new
                {
                    errorType = exception.GetType().Name,
                    errorMessage = exception.Message
                });

            throw;
        }
    }

    private static object BuildRiskInputPayload(RiskInputData riskInputData)
    {
        return new
        {
            projectCharacteristics = new
            {
                projectType = RiskDataContractMapper.ToContractValue(riskInputData.ProjectType),
                projectSize = RiskDataContractMapper.ToContractValue(riskInputData.ProjectSize),
                industryDomain = riskInputData.IndustryDomain
            },
            projectConstraints = new
            {
                budgetRange = RiskDataContractMapper.ToContractValue(riskInputData.BudgetRange),
                timelineDuration = RiskDataContractMapper.ToContractValue(riskInputData.TimelineDuration),
                resourceAvailability = RiskDataContractMapper.ToContractValue(riskInputData.ResourceAvailability)
            },
            operationalFactors = new
            {
                teamExperienceLevel = RiskDataContractMapper.ToContractValue(riskInputData.TeamExperienceLevel),
                technologyComplexity = RiskDataContractMapper.ToContractValue(riskInputData.TechnologyComplexity),
                externalDependencies = new
                {
                    count = riskInputData.ExternalDependenciesCount,
                    description = riskInputData.ExternalDependenciesDescription
                }
            },
            additionalContext = riskInputData.AdditionalContext
        };
    }

    private static object? BuildTeamContext(IReadOnlyList<TeamMember> teamMembers)
    {
        if (teamMembers.Count == 0)
            return null;

        var experienceDistribution = new Dictionary<string, int>
        {
            ["Junior"] = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Junior),
            ["Mid"] = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Mid),
            ["Senior"] = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Senior),
            ["Lead"] = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Lead)
        };

        var roleDistribution = teamMembers
            .GroupBy(
                member => string.IsNullOrWhiteSpace(member.Role) ? "Unspecified" : member.Role.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        var skills = teamMembers
            .SelectMany(member => member.Skills)
            .Select(skill => skill.SkillName.Trim())
            .Where(skillName => !string.IsNullOrWhiteSpace(skillName))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(skillName => skillName)
            .ToArray();

        return new
        {
            teamSize = teamMembers.Count,
            experienceDistribution,
            roleDistribution,
            skills
        };
    }
}
