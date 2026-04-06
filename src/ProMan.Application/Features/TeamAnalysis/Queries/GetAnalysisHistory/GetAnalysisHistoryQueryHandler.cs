using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamAnalysis.DTOs;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.TeamAnalysis.Queries.GetAnalysisHistory;

public class GetAnalysisHistoryQueryHandler : IRequestHandler<GetAnalysisHistoryQuery, AnalysisHistoryResultDto>
{
    private static readonly AnalysisType[] AllowedHistoryTypes = [AnalysisType.Individual, AnalysisType.Team];


    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public GetAnalysisHistoryQueryHandler(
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

    public async Task<AnalysisHistoryResultDto> Handle(GetAnalysisHistoryQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        AnalysisType? analysisTypeFilter = null;
        if (!string.IsNullOrWhiteSpace(request.AnalysisType))
        {
            if (!TeamAnalysisContractMapper.TryParseHistoryAnalysisType(request.AnalysisType, out var parsedAnalysisType))
                throw new BadRequestException(TeamAnalysisContractMapper.InvalidAnalysisTypeMessage);

            analysisTypeFilter = parsedAnalysisType;
        }

        if (request.MemberId.HasValue)
        {
            await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
                request.ProjectId,
                request.MemberId.Value,
                cancellationToken);
        }

        var analyses = await _analysisResultRepository.GetHistoryByProjectAsync(
            request.ProjectId,
            AllowedHistoryTypes,
            analysisTypeFilter,
            request.MemberId,
            cancellationToken);

        var items = analyses
            .Select(analysis => analysis.ToHistoryItem())
            .ToArray();

        return new AnalysisHistoryResultDto
        {
            Items = items,
            TotalCount = items.Length
        };
    }
}
