using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.Reports;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Reports.Queries.ExportReportAsPdf;

public class ExportReportAsPdfQueryHandler : IRequestHandler<ExportReportAsPdfQuery, PdfExportResultDto>
{
    private const int MaxPdfSizeInBytes = 50 * 1024 * 1024;

    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly IReportRepository _reportRepository;
    private readonly IPdfGenerationService _pdfGenerationService;
    private readonly ILogger<ExportReportAsPdfQueryHandler> _logger;

    public ExportReportAsPdfQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        IReportRepository reportRepository,
        IPdfGenerationService pdfGenerationService,
        ILogger<ExportReportAsPdfQueryHandler> logger)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _reportRepository = reportRepository;
        _pdfGenerationService = pdfGenerationService;
        _logger = logger;
    }

    public async Task<PdfExportResultDto> Handle(ExportReportAsPdfQuery request, CancellationToken cancellationToken)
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

        if (string.IsNullOrWhiteSpace(report.ReportContent))
            throw new ApiException(500, ReportContractMapper.ReportContentUnavailableMessage);

        ReportContentDto reportContent;
        try
        {
            reportContent = ReportJsonHelper.DeserializeContent(report.ReportContent);
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Failed to deserialize stored report content for report {ReportId}", report.Id);
            throw new ApiException(500, ReportContractMapper.ReportContentUnavailableMessage, innerException: exception);
        }

        if (!reportContent.IsExportable())
            throw new ApiException(500, ReportContractMapper.ReportContentUnavailableMessage);

        byte[] pdfBytes;
        try
        {
            pdfBytes = await _pdfGenerationService.GeneratePdfAsync(reportContent);
        }
        catch (ApiException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "PDF generation failed for report {ReportId}", report.Id);
            throw new ApiException(500, ReportContractMapper.PdfGenerationFailedMessage, innerException: exception);
        }

        if (pdfBytes.Length > MaxPdfSizeInBytes)
        {
            _logger.LogError(
                "Generated PDF for report {ReportId} exceeded maximum size: {PdfSize} bytes",
                report.Id,
                pdfBytes.Length);
            throw new ApiException(500, ReportContractMapper.ReportTooLargeToExportMessage);
        }

        return new PdfExportResultDto
        {
            Content = pdfBytes,
            ContentType = "application/pdf",
            FileName = ReportContractMapper.GeneratePdfFileName(
                reportContent.ReportType,
                reportContent.Header.ProjectName,
                reportContent.GeneratedAt)
        };
    }
}
