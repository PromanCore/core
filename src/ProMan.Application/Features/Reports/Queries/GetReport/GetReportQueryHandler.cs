using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.Reports;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Reports.Queries.GetReport;

public class GetReportQueryHandler : IRequestHandler<GetReportQuery, ReportResponseDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IReportRepository _reportRepository;

    public GetReportQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IReportRepository reportRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _reportRepository = reportRepository;
    }

    public async Task<ReportResponseDto> Handle(GetReportQuery request, CancellationToken cancellationToken)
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

        var content = ReportJsonHelper.DeserializeContent(report.ReportContent);
        return content.ToResponse(report.Id, ReportContractMapper.ToContractValue(report.ReportType));
    }
}
