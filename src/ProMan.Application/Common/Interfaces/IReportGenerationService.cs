using ProMan.Application.Common.Models.Reports;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Application.Common.Interfaces;

public interface IReportGenerationService
{
    Task<ReportContentDto> GenerateReportAsync(
        Guid projectId,
        ReportType type,
        Guid? memberId,
        User currentUser,
        CancellationToken cancellationToken = default);
}
