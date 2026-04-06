using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamAnalysis.DTOs;
using ProMan.Application.Features.TeamMembers;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamAnalysis.Commands.RequestTeamAnalysis;

public class RequestTeamAnalysisCommandHandler : IRequestHandler<RequestTeamAnalysisCommand, TeamAnalysisResponse>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IAnalysisStatusService _analysisStatusService;
    private readonly IPromptTemplateEngine _promptTemplateEngine;
    private readonly IAIApiClient _aiApiClient;
    private readonly IAIResponseValidator _aiResponseValidator;
    private readonly IAnalysisResultRepository _analysisResultRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public RequestTeamAnalysisCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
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
        _teamMemberRepository = teamMemberRepository;
        _analysisStatusService = analysisStatusService;
        _promptTemplateEngine = promptTemplateEngine;
        _aiApiClient = aiApiClient;
        _aiResponseValidator = aiResponseValidator;
        _analysisResultRepository = analysisResultRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<TeamAnalysisResponse> Handle(RequestTeamAnalysisCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        if (await _analysisStatusService.IsAnalysisInProgressAsync(request.ProjectId, AnalysisType.Team))
            throw new ConflictException(TeamAnalysisContractMapper.TeamAnalysisInProgressMessage);

        var teamMembers = await _teamMemberRepository.GetAllByProjectAsync(request.ProjectId, cancellationToken);
        if (teamMembers.Count == 0)
            throw new BadRequestException(TeamAnalysisContractMapper.EmptyTeamMessage);

        Guid analysisId;
        try
        {
            analysisId = await _analysisStatusService.SetStatusInProgressAsync(request.ProjectId, AnalysisType.Team);
        }
        catch (ConflictException)
        {
            throw new ConflictException(TeamAnalysisContractMapper.TeamAnalysisInProgressMessage);
        }

        try
        {
            var variables = new Dictionary<string, object>
            {
                ["teamMembers"] = teamMembers.Select(member => new
                {
                    name = member.Name,
                    role = member.Role,
                    experienceLevel = TeamMembersContractMapper.ToContractValue(member.ExperienceLevel),
                    skills = member.Skills
                        .OrderBy(skill => skill.SkillName)
                        .Select(skill => new
                        {
                            skillName = skill.SkillName,
                            proficiencyLevel = TeamMembersContractMapper.ToContractValue(skill.ProficiencyLevel)
                        })
                        .ToArray()
                }).ToArray(),
                ["teamSize"] = teamMembers.Count,
                ["projectName"] = project.ProjectName,
                ["projectType"] = ProjectContractMapper.ToContractValue(project.ProjectType) ?? string.Empty,
                ["industryDomain"] = project.IndustryDomain ?? string.Empty,
                ["projectDescription"] = project.Description ?? string.Empty
            };

            var expectedFormat = AIResponseSchemas.GetSchemaInstruction(AnalysisType.Team);
            var prompt = await _promptTemplateEngine.BuildPromptAsync(AnalysisType.Team, variables);
            var aiResponse = await _aiApiClient.SendPromptAsync(prompt, expectedFormat);
            var validationResult = _aiResponseValidator.ValidateAndParse<TeamAnalysisResponseDto>(
                aiResponse.RawResponse,
                AnalysisType.Team);

            if (!validationResult.IsValid || validationResult.ParsedResult is null)
                throw new AIInvalidResponseException();

            var resultJson = JsonSerializer.Serialize(validationResult.ParsedResult);
            await _analysisStatusService.SetStatusCompletedAsync(
                analysisId,
                resultJson,
                validationResult.IsPartialResponse,
                aiResponse.DataSourcesUsed);

            var analysis = await _analysisResultRepository.GetByIdAsync(analysisId, cancellationToken)
                ?? throw new NotFoundException("Analysis result not found");

            await _activityLogService.LogActivityAsync(
                project.Id,
                ActivityType.TeamAnalysisCompleted,
                $"Team analysis v{analysis.Version} completed.",
                userId,
                new
                {
                    version = analysis.Version,
                    teamSize = teamMembers.Count,
                    partialResponse = validationResult.IsPartialResponse
                });

            return analysis.ToContractResponse(validationResult.ParsedResult);
        }
        catch (Exception exception)
        {
            await _analysisStatusService.SetStatusFailedAsync(analysisId);

            await _activityLogService.LogActivityAsync(
                project.Id,
                ActivityType.TeamAnalysisFailed,
                "Team analysis failed.",
                userId,
                new
                {
                    teamSize = teamMembers.Count,
                    errorType = exception.GetType().Name,
                    errorMessage = exception.Message
                });

            throw;
        }
    }
}
