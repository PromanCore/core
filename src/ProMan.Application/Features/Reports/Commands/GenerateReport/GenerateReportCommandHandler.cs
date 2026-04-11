using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.Reports;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.TeamMembers.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Reports.Commands.GenerateReport;

public class GenerateReportCommandHandler : IRequestHandler<GenerateReportCommand, ReportResponseDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ITeamMemberAuthorizationService _teamMemberAuthorizationService;
    private readonly IAnalysisResultRepository _analysisResultRepository;
    private readonly IReportGenerationService _reportGenerationService;
    private readonly IReportRepository _reportRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public GenerateReportCommandHandler(
        ICurrentUserService currentUserService,
        IUserRepository userRepository,
        IProjectAuthorizationService projectAuthorizationService,
        ITeamMemberAuthorizationService teamMemberAuthorizationService,
        IAnalysisResultRepository analysisResultRepository,
        IReportGenerationService reportGenerationService,
        IReportRepository reportRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _projectAuthorizationService = projectAuthorizationService;
        _teamMemberAuthorizationService = teamMemberAuthorizationService;
        _analysisResultRepository = analysisResultRepository;
        _reportGenerationService = reportGenerationService;
        _reportRepository = reportRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ReportResponseDto> Handle(GenerateReportCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        if (!ReportContractMapper.TryParseReportType(request.ReportType, out var reportType))
            throw ReportContractMapper.CreateInvalidReportTypeValidationException();

        var currentUser = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found");

        if (reportType == ReportType.IndividualMember)
        {
            if (!request.MemberId.HasValue)
                throw ReportContractMapper.CreateMemberIdRequiredValidationException();

            await _teamMemberAuthorizationService.ValidateMemberBelongsToProjectAsync(
                request.ProjectId,
                request.MemberId.Value,
                cancellationToken);

            var individualAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(
                request.ProjectId,
                AnalysisType.Individual,
                request.MemberId.Value,
                cancellationToken);

            if (individualAnalysis is null)
                throw new BadRequestException(ReportContractMapper.NoIndividualAnalysisMessage);
        }
        else if (reportType == ReportType.FullProjectSummary)
        {
            var hasAnyAnalysis =
                await _analysisResultRepository.GetLatestCompletedAsync(request.ProjectId, AnalysisType.Team, null, cancellationToken) is not null
                || await _analysisResultRepository.GetLatestCompletedAsync(request.ProjectId, AnalysisType.Risk, null, cancellationToken) is not null
                || await _analysisResultRepository.GetLatestCompletedAsync(request.ProjectId, AnalysisType.Success, null, cancellationToken) is not null;

            if (!hasAnyAnalysis)
                throw new BadRequestException(ReportContractMapper.NoAnalysesForFullSummaryMessage);
        }
        else
        {
            var requiredAnalysisType = reportType switch
            {
                ReportType.TeamOptimization => AnalysisType.Team,
                ReportType.RiskAnalysis => AnalysisType.Risk,
                ReportType.SuccessPrediction => AnalysisType.Success,
                _ => throw new InvalidOperationException("Unsupported report type.")
            };

            var analysis = await _analysisResultRepository.GetLatestCompletedAsync(
                request.ProjectId,
                requiredAnalysisType,
                null,
                cancellationToken);

            if (analysis is null)
                throw new BadRequestException(ReportContractMapper.GetMissingAnalysisMessage(reportType));
        }

        var content = await _reportGenerationService.GenerateReportAsync(
            request.ProjectId,
            reportType,
            request.MemberId,
            currentUser,
            cancellationToken);

        var report = new Report
        {
            ProjectId = request.ProjectId,
            MemberId = content.MemberId,
            ReportType = reportType,
            ReportContent = ReportJsonHelper.SerializeContent(content),
            GeneratedAt = content.GeneratedAt
        };

        await _reportRepository.AddAsync(report, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            request.ProjectId,
            ActivityType.ReportGenerated,
            $"{ReportContractMapper.ToContractValue(reportType)} report generated.",
            userId,
            new
            {
                reportId = report.Id,
                reportType = ReportContractMapper.ToContractValue(reportType),
                memberId = content.MemberId
            });

        return content.ToResponse(report.Id, ReportContractMapper.ToContractValue(reportType));
    }
}
