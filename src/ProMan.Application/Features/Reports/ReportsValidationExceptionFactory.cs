using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Reports.Commands.GenerateReport;

namespace ProMan.Application.Features.Reports;

public static class ReportsValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
    {
        return request switch
        {
            GenerateReportCommand => CreateGenerateReportValidationException(failures),
            _ => new ValidationException(failures)
        };
    }

    private static ValidationException CreateGenerateReportValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var memberIdFailure = failures.FirstOrDefault(failure =>
            failure.PropertyName == nameof(GenerateReportCommand.MemberId));
        if (memberIdFailure is not null)
        {
            return new ValidationException(
                memberIdFailure.ErrorMessage,
                new[]
                {
                    new ApiErrorDetail
                    {
                        Field = "memberId",
                        Message = memberIdFailure.ErrorMessage
                    }
                });
        }

        var reportTypeFailure = failures.FirstOrDefault(failure =>
            failure.PropertyName == nameof(GenerateReportCommand.ReportType));
        if (reportTypeFailure is not null)
        {
            return new ValidationException(
                reportTypeFailure.ErrorMessage,
                new[]
                {
                    new ApiErrorDetail
                    {
                        Field = "reportType",
                        Message = reportTypeFailure.ErrorMessage
                    }
                });
        }

        return new ValidationException(failures);
    }
}
