using FluentValidation.Results;
using System.Text.Json;
using ProMan.Application.Common.Models;

namespace ProMan.Application.Common.Exceptions;

public class ValidationException : ApiException
{
    public const string DefaultMessage = "One or more validation failures have occurred.";

    public ValidationException() : this(DefaultMessage)
    {
    }

    public ValidationException(string message, IEnumerable<ApiErrorDetail>? details = null)
        : base(400, message, details)
    {
    }

    public ValidationException(IEnumerable<ValidationFailure> failures)
        : this(DefaultMessage, failures.Select(ToApiErrorDetail))
    {
    }

    private static ApiErrorDetail ToApiErrorDetail(ValidationFailure failure)
    {
        return new ApiErrorDetail
        {
            Field = JsonNamingPolicy.CamelCase.ConvertName(failure.PropertyName),
            Message = failure.ErrorMessage
        };
    }
}
