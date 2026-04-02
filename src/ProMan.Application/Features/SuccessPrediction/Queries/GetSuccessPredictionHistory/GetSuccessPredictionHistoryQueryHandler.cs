using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.SuccessPrediction.DTOs;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.SuccessPrediction.Queries.GetSuccessPredictionHistory;

public class GetSuccessPredictionHistoryQueryHandler
    : IRequestHandler<GetSuccessPredictionHistoryQuery, SuccessPredictionHistoryResultDto>
{
    private static readonly AnalysisType[] AllowedHistoryTypes = [AnalysisType.Success];

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public GetSuccessPredictionHistoryQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IAnalysisResultRepository analysisResultRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<SuccessPredictionHistoryResultDto> Handle(
        GetSuccessPredictionHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var analyses = await _analysisResultRepository.GetHistoryByProjectAsync(
            request.ProjectId,
            AllowedHistoryTypes,
            null,
            null,
            cancellationToken);

        var items = analyses
            .Where(analysis => analysis.Status is AnalysisStatus.Completed or AnalysisStatus.Failed)
            .Select(analysis => analysis.ToHistoryItem())
            .ToArray();

        return new SuccessPredictionHistoryResultDto
        {
            Items = items,
            TotalCount = items.Length
        };
    }
}
