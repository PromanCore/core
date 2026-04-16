using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Notes.Commands.AddFollowUpNote;

namespace ProMan.Application.Features.Notes;

public static class NotesValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
        where TRequest : notnull
    {
        return request switch
        {
            AddFollowUpNoteCommand => CreateAddFollowUpNoteValidationException(failures),
            _ => new ValidationException(failures)
        };
    }

    private static ValidationException CreateAddFollowUpNoteValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var firstFailure = failures[0];
        return new ValidationException(firstFailure.ErrorMessage, failures.Select(ToDetail));
    }

    private static ApiErrorDetail ToDetail(ValidationFailure failure)
    {
        return new ApiErrorDetail
        {
            Field = ToCamelCase(failure.PropertyName),
            Message = failure.ErrorMessage
        };
    }

    private static string ToCamelCase(string value)
    {
        return string.IsNullOrEmpty(value)
            ? value
            : char.ToLowerInvariant(value[0]) + value[1..];
    }
}
