using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.SuccessData;
using ProMan.Application.Features.SuccessData.DTOs;
using ProMan.Application.Features.SuccessPrediction.DTOs;
using ProMan.Application.Features.TeamMembers;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.SuccessPrediction.Commands.RequestSuccessPrediction;

public class RequestSuccessPredictionCommandHandler
    : IRequestHandler<RequestSuccessPredictionCommand, SuccessPredictionResponse>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ISuccessInputDataRepository _successInputDataRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IAnalysisStatusService _analysisStatusService;
    private readonly IPromptTemplateEngine _promptTemplateEngine;
    private readonly IAIApiClient _aiApiClient;
    private readonly IAIResponseValidator _aiResponseValidator;
    private readonly IAnalysisResultRepository _analysisResultRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public RequestSuccessPredictionCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ISuccessInputDataRepository successInputDataRepository,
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
        _successInputDataRepository = successInputDataRepository;
        _teamMemberRepository = teamMemberRepository;
        _analysisStatusService = analysisStatusService;
        _promptTemplateEngine = promptTemplateEngine;
        _aiApiClient = aiApiClient;
        _aiResponseValidator = aiResponseValidator;
        _analysisResultRepository = analysisResultRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<SuccessPredictionResponse> Handle(
        RequestSuccessPredictionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        if (await _analysisStatusService.IsAnalysisInProgressAsync(request.ProjectId, AnalysisType.Success))
            throw new ConflictException(SuccessPredictionContractMapper.PredictionInProgressMessage);

        var successInputData = await _successInputDataRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
        if (successInputData is null)
            throw new BadRequestException(SuccessPredictionContractMapper.NoSuccessDataMessage);

        if (!successInputData.IsReadyForPrediction())
            throw new BadRequestException(SuccessPredictionContractMapper.InsufficientSuccessDataMessage);

        Guid predictionId;
        try
        {
            predictionId = await _analysisStatusService.SetStatusInProgressAsync(request.ProjectId, AnalysisType.Success);
        }
        catch (ConflictException)
        {
            throw new ConflictException(SuccessPredictionContractMapper.PredictionInProgressMessage);
        }

        try
        {
            var teamMembers = await _teamMemberRepository.GetAllByProjectAsync(request.ProjectId, cancellationToken);
            var latestTeamAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(
                request.ProjectId,
                AnalysisType.Team,
                null,
                cancellationToken);
            var latestRiskAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(
                request.ProjectId,
                AnalysisType.Risk,
                null,
                cancellationToken);

            var teamContext = BuildTeamContext(teamMembers, latestTeamAnalysis);
            var riskContext = BuildRiskContext(latestRiskAnalysis);
            var dataSourcesUsed = JsonSerializer.Serialize(new
            {
                teamData = teamContext is not null,
                riskData = riskContext is not null
            });

            var variables = new Dictionary<string, object>
            {
                ["successInputData"] = BuildSuccessInputPayload(successInputData),
                ["projectContext"] = new
                {
                    projectName = project.ProjectName,
                    projectType = ProjectContractMapper.ToContractValue(project.ProjectType),
                    industryDomain = project.IndustryDomain,
                    description = project.Description,
                    startDate = project.StartDate?.ToString("yyyy-MM-dd"),
                    expectedEndDate = project.ExpectedEndDate?.ToString("yyyy-MM-dd")
                },
                ["teamContext"] = teamContext!,
                ["riskContext"] = riskContext!
            };

            var expectedFormat = AIResponseSchemas.GetSchemaInstruction(AnalysisType.Success);
            var prompt = await _promptTemplateEngine.BuildPromptAsync(AnalysisType.Success, variables);
            var aiResponse = await _aiApiClient.SendPromptAsync(prompt, expectedFormat);
            var validationResult = _aiResponseValidator.ValidateAndParse<SuccessPredictionResponseDto>(
                aiResponse.RawResponse,
                AnalysisType.Success);

            if (!validationResult.IsValid || validationResult.ParsedResult is null)
                throw new AIInvalidResponseException();

            var resultJson = JsonSerializer.Serialize(validationResult.ParsedResult);
            await _analysisStatusService.SetStatusCompletedAsync(
                predictionId,
                resultJson,
                validationResult.IsPartialResponse,
                dataSourcesUsed);

            var analysis = await _analysisResultRepository.GetByIdAsync(predictionId, cancellationToken)
                ?? throw new NotFoundException("Analysis result not found");

            await _activityLogService.LogActivityAsync(
                project.Id,
                ActivityType.PredictionCompleted,
                $"Success prediction v{analysis.Version} completed.",
                userId,
                new
                {
                    version = analysis.Version,
                    teamDataIncluded = teamContext is not null,
                    riskDataIncluded = riskContext is not null,
                    partialResponse = validationResult.IsPartialResponse
                });

            return analysis.ToContractResponse(validationResult.ParsedResult);
        }
        catch (Exception exception)
        {
            await _analysisStatusService.SetStatusFailedAsync(predictionId);

            await _activityLogService.LogActivityAsync(
                project.Id,
                ActivityType.PredictionFailed,
                "Success prediction failed.",
                userId,
                new
                {
                    errorType = exception.GetType().Name,
                    errorMessage = exception.Message
                });

            throw;
        }
    }

    private static object BuildSuccessInputPayload(SuccessInputData successInputData)
    {
        return new
        {
            planningIndicators = new
            {
                projectGoalsClarity = successInputData.ProjectGoalsClarity,
                requirementsStability = successInputData.RequirementsStability,
                stakeholderInvolvement = SuccessDataContractMapper.ToContractValue(successInputData.StakeholderInvolvement)
            },
            executionReadiness = new
            {
                teamCapabilityAlignment = successInputData.TeamCapabilityAlignment,
                toolTechnologyReadiness = successInputData.ToolTechnologyReadiness,
                riskMitigationPlanning = SuccessDataContractMapper.ToContractValue(successInputData.RiskMitigationPlanning)
            },
            performanceMetrics = new
            {
                historicalPerformance = SuccessDataContractMapper.ToContractValue(successInputData.HistoricalPerformance),
                expectedKPIs = successInputData.ExpectedKPIs
                    .OrderBy(kpi => kpi.KpiName)
                    .Select(kpi => new
                    {
                        kpiName = kpi.KpiName,
                        targetValue = kpi.TargetValue,
                        unit = kpi.Unit
                    })
                    .ToArray(),
                qualityBenchmarks = successInputData.QualityBenchmarks
            },
            additionalContext = successInputData.AdditionalContext
        };
    }

    private static object? BuildTeamContext(
        IReadOnlyList<TeamMember> teamMembers,
        AnalysisResult? latestTeamAnalysis)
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

        var latestTeamAnalysisPayload = ParseTeamAnalysisHighlights(latestTeamAnalysis);

        return new
        {
            teamSize = teamMembers.Count,
            experienceDistribution,
            roleDistribution,
            skills,
            latestTeamAnalysis = latestTeamAnalysisPayload
        };
    }

    private static object? BuildRiskContext(AnalysisResult? latestRiskAnalysis)
    {
        if (latestRiskAnalysis is null || string.IsNullOrWhiteSpace(latestRiskAnalysis.ResultData))
            return null;

        try
        {
            var payload = JsonSerializer.Deserialize<RiskAnalysisResponseDto>(latestRiskAnalysis.ResultData, JsonOptions);
            if (payload is null)
                return null;

            return new
            {
                riskHealthScore = payload.OverallRiskHealthScore,
                topRisks = payload.IdentifiedRisks
                    .Where(risk => !string.IsNullOrWhiteSpace(risk.RiskName) && !string.IsNullOrWhiteSpace(risk.Level))
                    .Take(3)
                    .Select(risk => new
                    {
                        name = risk.RiskName,
                        level = risk.Level
                    })
                    .ToArray(),
                topRecommendations = payload.SummaryAndRecommendations.ActionableRecommendations
                    .Select(recommendation => recommendation.Recommendation)
                    .Where(recommendation => !string.IsNullOrWhiteSpace(recommendation))
                    .Take(3)
                    .ToArray()
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static object? ParseTeamAnalysisHighlights(AnalysisResult? latestTeamAnalysis)
    {
        if (latestTeamAnalysis is null || string.IsNullOrWhiteSpace(latestTeamAnalysis.ResultData))
            return null;

        try
        {
            var payload = JsonSerializer.Deserialize<TeamAnalysisResponseDto>(latestTeamAnalysis.ResultData, JsonOptions);
            if (payload is null)
                return null;

            var gaps = payload.CapabilityGaps
                .Select(gap => !string.IsNullOrWhiteSpace(gap.GapName) ? gap.GapName : gap.Description)
                .Concat(payload.SkillCoverageAnalysis.Gaps)
                .Where(gap => !string.IsNullOrWhiteSpace(gap))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(5)
                .ToArray();

            return new
            {
                compositionScore = payload.TeamCompositionBalance.OverallScore,
                skillCoverageScore = payload.SkillCoverageAnalysis.CoverageScore,
                strengths = payload.TeamStrengths
                    .Where(strength => !string.IsNullOrWhiteSpace(strength))
                    .Take(5)
                    .ToArray(),
                gaps
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
