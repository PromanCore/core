using MediatR;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.Reports;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Reports.Queries.GetReportHistory;

public class GetReportHistoryQueryHandler : IRequestHandler<GetReportHistoryQuery, ReportHistoryResultDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IReportRepository _reportRepository;

    public GetReportHistoryQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IReportRepository reportRepository)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _reportRepository = reportRepository;
    }

    public async Task<ReportHistoryResultDto> Handle(GetReportHistoryQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        if (request.Page < 1 || request.PageSize is < 1 or > 100)
            throw new BadRequestException(ReportContractMapper.InvalidPaginationMessage);

        Domain.Enums.ReportType? reportTypeFilter = null;
        if (!string.IsNullOrWhiteSpace(request.ReportType))
        {
            if (!ReportContractMapper.TryParseReportType(request.ReportType, out var parsedReportType))
                throw new BadRequestException(ReportContractMapper.InvalidReportTypeFilterMessage);

            reportTypeFilter = parsedReportType;
        }

        var (items, totalCount) = await _reportRepository.GetPagedByProjectAsync(
            request.ProjectId,
            reportTypeFilter,
            request.Page,
            request.PageSize,
            cancellationToken);

        return new ReportHistoryResultDto
        {
            Items = items.Select(report => new ReportHistoryItemDto
            {
                ReportId = report.Id,
                ReportType = ReportContractMapper.ToContractValue(report.ReportType),
                GeneratedAt = report.GeneratedAt,
                MemberName = report.MemberId.HasValue
                    ? report.Member?.Name ?? "Deleted Member"
                    : null
            }).ToArray(),
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }
}
