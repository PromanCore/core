using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamAnalysis.DTOs;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamAnalysis.Queries.GetTeamAnalysisResult;

public class GetTeamAnalysisResultQueryHandler : IRequestHandler<GetTeamAnalysisResultQuery, TeamAnalysisResponse>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public GetTeamAnalysisResultQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IAnalysisResultRepository analysisResultRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<TeamAnalysisResponse> Handle(
        GetTeamAnalysisResultQuery request,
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

        var analysis = analysisId.HasValue
            ? await _analysisResultRepository.GetByIdAsync(analysisId.Value, cancellationToken)
            : await _analysisResultRepository.GetLatestCompletedAsync(request.ProjectId, AnalysisType.Team, null, cancellationToken);

        if (analysis is null
            || analysis.ProjectId != request.ProjectId
            || analysis.AnalysisType != AnalysisType.Team
            || analysis.Status != AnalysisStatus.Completed)
        {
            throw new NotFoundException(
                analysisId.HasValue
                    ? TeamAnalysisContractMapper.TeamAnalysisNotFoundMessage
                    : TeamAnalysisContractMapper.NoTeamAnalysisResultsFoundMessage);
        }

        var payload = JsonSerializer.Deserialize<TeamAnalysisResponseDto>(analysis.ResultData, JsonOptions)
            ?? throw new JsonException("Team analysis payload could not be deserialized.");

        return analysis.ToContractResponse(payload);
    }
}
