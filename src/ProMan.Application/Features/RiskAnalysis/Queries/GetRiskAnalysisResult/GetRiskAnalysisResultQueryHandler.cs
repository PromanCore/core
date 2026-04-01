using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.RiskAnalysis.DTOs;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.RiskAnalysis.Queries.GetRiskAnalysisResult;

public class GetRiskAnalysisResultQueryHandler : IRequestHandler<GetRiskAnalysisResultQuery, RiskAnalysisResponse>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public GetRiskAnalysisResultQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IAnalysisResultRepository analysisResultRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<RiskAnalysisResponse> Handle(GetRiskAnalysisResultQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var analysis = request.AnalysisId.HasValue
            ? await _analysisResultRepository.GetByIdAsync(request.AnalysisId.Value, cancellationToken)
            : await _analysisResultRepository.GetLatestCompletedAsync(request.ProjectId, AnalysisType.Risk, null, cancellationToken);

        if (analysis is null)
        {
            throw new NotFoundException(
                request.AnalysisId.HasValue
                    ? RiskAnalysisContractMapper.RiskAnalysisNotFoundMessage
                    : RiskAnalysisContractMapper.NoResultsFoundMessage);
        }

        if (analysis.ProjectId != request.ProjectId
            || analysis.AnalysisType != AnalysisType.Risk
            || analysis.Status != AnalysisStatus.Completed)
        {
            throw new NotFoundException(
                request.AnalysisId.HasValue
                    ? RiskAnalysisContractMapper.RiskAnalysisNotFoundMessage
                    : RiskAnalysisContractMapper.NoResultsFoundMessage);
        }

        var payload = JsonSerializer.Deserialize<RiskAnalysisResponseDto>(analysis.ResultData, JsonOptions)
            ?? throw new JsonException("Risk analysis payload could not be deserialized.");

        return analysis.ToContractResponse(payload);
    }
}
