using System.Text.Json;
using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.SuccessPrediction.DTOs;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.SuccessPrediction.Queries.GetSuccessPredictionResult;

public class GetSuccessPredictionResultQueryHandler
    : IRequestHandler<GetSuccessPredictionResultQuery, SuccessPredictionResponse>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public GetSuccessPredictionResultQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IAnalysisResultRepository analysisResultRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<SuccessPredictionResponse> Handle(
        GetSuccessPredictionResultQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var analysis = request.PredictionId.HasValue
            ? await _analysisResultRepository.GetByIdAsync(request.PredictionId.Value, cancellationToken)
            : await _analysisResultRepository.GetLatestCompletedAsync(request.ProjectId, AnalysisType.Success, null, cancellationToken);

        if (analysis is null)
        {
            throw new NotFoundException(
                request.PredictionId.HasValue
                    ? SuccessPredictionContractMapper.PredictionNotFoundMessage
                    : SuccessPredictionContractMapper.NoResultsFoundMessage);
        }

        if (analysis.ProjectId != request.ProjectId
            || analysis.AnalysisType != AnalysisType.Success
            || analysis.Status != AnalysisStatus.Completed)
        {
            throw new NotFoundException(
                request.PredictionId.HasValue
                    ? SuccessPredictionContractMapper.PredictionNotFoundMessage
                    : SuccessPredictionContractMapper.NoResultsFoundMessage);
        }

        var payload = JsonSerializer.Deserialize<SuccessPredictionResponseDto>(analysis.ResultData, JsonOptions)
            ?? throw new JsonException("Success prediction payload could not be deserialized.");

        return analysis.ToContractResponse(payload);
    }
}
