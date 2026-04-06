using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamAnalysis.DTOs;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamAnalysis.Queries.GetIndividualAnalysisResult;

public class GetIndividualAnalysisResultQueryHandler : IRequestHandler<GetIndividualAnalysisResultQuery, IndividualAnalysisResponse>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public GetIndividualAnalysisResultQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        IAnalysisResultRepository analysisResultRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<IndividualAnalysisResponse> Handle(
        GetIndividualAnalysisResultQuery request,
        CancellationToken cancellationToken)
    {
        Guid? analysisId = null;
        if (!string.IsNullOrWhiteSpace(request.AnalysisId))
        {
            if (!Guid.TryParse(request.AnalysisId, out var parsedAnalysisId))
                throw new BadRequestException(TeamAnalysisContractMapper.InvalidAnalysisIdFormatMessage);

            analysisId = parsedAnalysisId;
        }

        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);
        var member = await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
            request.ProjectId,
            request.MemberId,
            cancellationToken);

        var analysis = analysisId.HasValue
            ? await _analysisResultRepository.GetByIdAsync(analysisId.Value, cancellationToken)
            : await _analysisResultRepository.GetLatestCompletedAsync(
                request.ProjectId,
                AnalysisType.Individual,
                request.MemberId,
                cancellationToken);

        if (analysis is null
            || analysis.ProjectId != request.ProjectId
            || analysis.AnalysisType != AnalysisType.Individual
            || analysis.MemberId != request.MemberId
            || analysis.Status != AnalysisStatus.Completed)
        {
            throw new NotFoundException(
                analysisId.HasValue
                    ? TeamAnalysisContractMapper.IndividualAnalysisNotFoundMessage
                    : TeamAnalysisContractMapper.NoIndividualAnalysisResultsFoundMessage);
        }

        var payload = JsonSerializer.Deserialize<IndividualAnalysisResponseDto>(analysis.ResultData, JsonOptions)
            ?? throw new JsonException("Individual analysis payload could not be deserialized.");

        return analysis.ToContractResponse(member.Id, member.Name, payload);
    }
}
