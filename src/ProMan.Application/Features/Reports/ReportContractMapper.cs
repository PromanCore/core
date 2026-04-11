using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Domain.Enums;

namespace ProMan.Application.Features.Reports;

internal static class ReportContractMapper
{
    public const string AllowedReportTypes =
        "Individual Member, Team Optimization, Risk Analysis, Success Prediction, Full Project Summary";
    public const string InvalidReportTypeMessage =
        "Invalid report type. Allowed values: Individual Member, Team Optimization, Risk Analysis, Success Prediction, Full Project Summary";
    public const string InvalidReportTypeFilterMessage =
        "Invalid report type filter. Allowed values: Individual Member, Team Optimization, Risk Analysis, Success Prediction, Full Project Summary";
    public const string MemberIdRequiredMessage = "Member ID is required for Individual Member reports";
    public const string NoIndividualAnalysisMessage =
        "No individual analysis exists for this team member. Please run an analysis first";
    public const string NoAnalysesForFullSummaryMessage =
        "No analyses available for this project. Please complete at least one analysis before generating a summary report";
    public const string InvalidPaginationMessage = "Invalid pagination parameters";
    public const string ReportNotFoundMessage = "Report not found";
    public const string ReportContentUnavailableMessage = "Report content is unavailable for export";
    public const string PdfGenerationFailedMessage = "Failed to generate PDF. Please try again";
    public const string ReportTooLargeToExportMessage = "Report is too large to export. Please contact support";

    private static readonly Dictionary<string, ReportType> ReportTypeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Individual Member"] = ReportType.IndividualMember,
        ["Team Optimization"] = ReportType.TeamOptimization,
        ["Risk Analysis"] = ReportType.RiskAnalysis,
        ["Success Prediction"] = ReportType.SuccessPrediction,
        ["Full Project Summary"] = ReportType.FullProjectSummary
    };

    public static bool TryParseReportType(string? value, out ReportType reportType)
    {
        reportType = default;
        return !string.IsNullOrWhiteSpace(value)
               && ReportTypeMap.TryGetValue(value.Trim(), out reportType);
    }

    public static string ToContractValue(ReportType reportType)
    {
        return reportType switch
        {
            ReportType.IndividualMember => "Individual Member",
            ReportType.TeamOptimization => "Team Optimization",
            ReportType.RiskAnalysis => "Risk Analysis",
            ReportType.SuccessPrediction => "Success Prediction",
            ReportType.FullProjectSummary => "Full Project Summary",
            _ => reportType.ToString()
        };
    }

    public static string GetMissingAnalysisMessage(ReportType reportType)
    {
        return $"No {ToContractValue(reportType)} analysis exists for this project. Please run the analysis first";
    }

    public static string GeneratePdfFileName(string reportType, string projectName, DateTime date)
    {
        var normalizedReportType = string.Concat(
            reportType.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        var sanitizedProjectName = new string(
            projectName
                .Trim()
                .Select(character => character switch
                {
                    ' ' => '_',
                    _ when char.IsLetterOrDigit(character) || character is '_' or '-' => character,
                    _ => '\0'
                })
                .Where(character => character != '\0')
                .ToArray());

        sanitizedProjectName = string.Join(
            "_",
            sanitizedProjectName
                .Split('_', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        if (sanitizedProjectName.Length > 30)
            sanitizedProjectName = sanitizedProjectName[..30].TrimEnd('_');

        if (string.IsNullOrWhiteSpace(sanitizedProjectName))
            sanitizedProjectName = "Project";

        return $"ProMan_{normalizedReportType}_{sanitizedProjectName}_{date:yyyyMMdd}.pdf";
    }

    public static ValidationException CreateInvalidReportTypeValidationException()
    {
        return new ValidationException(
            InvalidReportTypeMessage,
            new[]
            {
                new ApiErrorDetail
                {
                    Field = "reportType",
                    Message = InvalidReportTypeMessage
                }
            });
    }

    public static ValidationException CreateMemberIdRequiredValidationException()
    {
        return new ValidationException(
            MemberIdRequiredMessage,
            new[]
            {
                new ApiErrorDetail
                {
                    Field = "memberId",
                    Message = MemberIdRequiredMessage
                }
            });
    }
}
