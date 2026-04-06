using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamAnalysis.DTOs;
using ProMan.Application.Features.TeamMembers;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamAnalysis.Commands.RequestIndividualAnalysis;

public class RequestIndividualAnalysisCommandHandler : IRequestHandler<RequestIndividualAnalysisCommand, IndividualAnalysisResponse>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IAnalysisStatusService _analysisStatusService;
    private readonly IPromptTemplateEngine _promptTemplateEngine;
    private readonly IAIApiClient _aiApiClient;
    private readonly IAIResponseValidator _aiResponseValidator;
    private readonly IAnalysisResultRepository _analysisResultRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public RequestIndividualAnalysisCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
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
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _analysisStatusService = analysisStatusService;
        _promptTemplateEngine = promptTemplateEngine;
        _aiApiClient = aiApiClient;
        _aiResponseValidator = aiResponseValidator;
        _analysisResultRepository = analysisResultRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IndividualAnalysisResponse> Handle(RequestIndividualAnalysisCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);
        var member = await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);

        if (await _analysisStatusService.IsAnalysisInProgressAsync(request.ProjectId, AnalysisType.Individual, request.MemberId))
        {
            throw new ConflictException(TeamAnalysisContractMapper.IndividualAnalysisInProgressMessage);
        }

        if (string.IsNullOrWhiteSpace(member.Name) || member.Skills.Count == 0)
            throw new BadRequestException(TeamAnalysisContractMapper.InsufficientMemberDataMessage);

        Guid analysisId;
        try
        {
            analysisId = await _analysisStatusService.SetStatusInProgressAsync(request.ProjectId, AnalysisType.Individual, request.MemberId);
        }
        catch (ConflictException)
        {
            throw new ConflictException(TeamAnalysisContractMapper.IndividualAnalysisInProgressMessage);
        }

        try
        {
            var variables = new Dictionary<string, object>
            {
                ["memberName"] = member.Name,
                ["memberRole"] = member.Role ?? string.Empty,
                ["memberExperienceLevel"] = TeamMembersContractMapper.ToContractValue(member.ExperienceLevel) ?? string.Empty,
                ["memberSkills"] = member.Skills
                    .OrderBy(skill => skill.SkillName)
                    .Select(skill => new
                    {
                        skillName = skill.SkillName,
                        proficiencyLevel = TeamMembersContractMapper.ToContractValue(skill.ProficiencyLevel)
                    })
                    .ToArray(),
                ["memberNotes"] = member.FollowUpNotes
                    .OrderByDescending(note => note.CreatedAt)
                    .Select(note => new
                    {
                        title = note.Title,
                        content = note.Content,
                        createdAt = note.CreatedAt
                    })
                    .ToArray(),
                ["projectName"] = project.ProjectName,
                ["projectType"] = ProjectContractMapper.ToContractValue(project.ProjectType) ?? string.Empty,
                ["industryDomain"] = project.IndustryDomain ?? string.Empty
            };

            var expectedFormat = AIResponseSchemas.GetSchemaInstruction(AnalysisType.Individual);
            var prompt = await _promptTemplateEngine.BuildPromptAsync(AnalysisType.Individual, variables);
            var aiResponse = await _aiApiClient.SendPromptAsync(prompt, expectedFormat);
            var validationResult = _aiResponseValidator.ValidateAndParse<IndividualAnalysisResponseDto>(
                aiResponse.RawResponse,
                AnalysisType.Individual);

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
                ActivityType.IndividualAnalysisCompleted,
                $"Individual analysis v{analysis.Version} completed for '{member.Name}'.",
                userId,
                new
                {
                    memberId = member.Id,
                    memberName = member.Name,
                    version = analysis.Version,
                    partialResponse = validationResult.IsPartialResponse
                });

            return analysis.ToContractResponse(member.Id, member.Name, validationResult.ParsedResult);
        }
        catch (Exception exception)
        {
            await _analysisStatusService.SetStatusFailedAsync(analysisId);

            await _activityLogService.LogActivityAsync(
                project.Id,
                ActivityType.IndividualAnalysisFailed,
                $"Individual analysis failed for '{member.Name}'.",
                userId,
                new
                {
                    memberId = member.Id,
                    memberName = member.Name,
                    errorType = exception.GetType().Name,
                    errorMessage = exception.Message
                });

            throw;
        }
    }
}
