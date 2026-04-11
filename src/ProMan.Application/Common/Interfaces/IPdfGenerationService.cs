using ProMan.Application.Common.Models.Reports;

namespace ProMan.Application.Common.Interfaces;

public interface IPdfGenerationService
{
    Task<byte[]> GeneratePdfAsync(ReportContentDto report);
}
