using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Projects.DTOs;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQueryHandler : IRequestHandler<GetProjectDetailsQuery, ProjectDetailsDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;
    private readonly IReportRepository _reportRepository;

    public GetProjectDetailsQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IAnalysisResultRepository analysisResultRepository,
        IReportRepository reportRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
        _reportRepository = reportRepository;
    }

    public async Task<ProjectDetailsDto> Handle(GetProjectDetailsQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        var project = await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var teamAnalysis = await _analysisResultRepository.GetLatestAsync(project.Id, AnalysisType.Team, null, cancellationToken);
        var riskAnalysis = await _analysisResultRepository.GetLatestAsync(project.Id, AnalysisType.Risk, null, cancellationToken);
        var successAnalysis = await _analysisResultRepository.GetLatestAsync(project.Id, AnalysisType.Success, null, cancellationToken);
        var reportCount = await _reportRepository.CountByProjectAsync(project.Id, cancellationToken);

        return new ProjectDetailsDto
        {
            Project = project.ToDetailsProjectDto(),
            TeamSummary = new ProjectTeamSummaryDto
            {
                MemberCount = project.TeamMemberCount
            },
            ModuleStatuses = new ProjectModuleStatusesDto
            {
                TeamOptimization = ToModuleStatus(teamAnalysis),
                RiskAnalysis = ToModuleStatus(riskAnalysis),
                SuccessPrediction = ToModuleStatus(successAnalysis)
            },
            ReportCount = reportCount
        };
    }

    private static ProjectModuleStatusDto ToModuleStatus(AnalysisResult? analysisResult)
    {
        return analysisResult is null
            ? new ProjectModuleStatusDto
            {
                Status = "not_started",
                LatestAnalysisTimestamp = null
            }
            : new ProjectModuleStatusDto
            {
                Status = ProjectContractMapper.ToContractValue(analysisResult.Status),
                LatestAnalysisTimestamp = analysisResult.UpdatedAt
            };
    }
}
