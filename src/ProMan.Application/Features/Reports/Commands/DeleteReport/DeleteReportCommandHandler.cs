using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.Reports;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Reports.Commands.DeleteReport;

public class DeleteReportCommandHandler : IRequestHandler<DeleteReportCommand, DeleteReportResultDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IReportRepository _reportRepository;
    private readonly IActivityLogService _activityLogService;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteReportCommandHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IReportRepository reportRepository,
        IActivityLogService activityLogService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _reportRepository = reportRepository;
        _activityLogService = activityLogService;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeleteReportResultDto> Handle(DeleteReportCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var report = await _reportRepository.GetByIdWithProjectCheckAsync(
            request.ReportId,
            request.ProjectId,
            cancellationToken);

        if (report is null)
            throw new NotFoundException(ReportContractMapper.ReportNotFoundMessage);

        _reportRepository.Delete(report);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityLogService.LogActivityAsync(
            request.ProjectId,
            ActivityType.ReportDeleted,
            $"{ReportContractMapper.ToContractValue(report.ReportType)} report deleted.",
            userId,
            new
            {
                reportId = report.Id,
                reportType = ReportContractMapper.ToContractValue(report.ReportType),
                memberId = report.MemberId
            });

        return new DeleteReportResultDto
        {
            Message = "Report deleted successfully"
        };
    }
}
