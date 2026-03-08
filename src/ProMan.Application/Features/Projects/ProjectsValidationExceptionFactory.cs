using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Projects.Commands.CreateProject;
using ProMan.Application.Features.Projects.Commands.UpdateProject;
using ProMan.Application.Features.Projects.Queries.GetProjects;

namespace ProMan.Application.Features.Projects;

public static class ProjectsValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
        where TRequest : notnull
    {
        return request switch
        {
            CreateProjectCommand => CreateProjectValidationException(failures),
            UpdateProjectCommand => CreateUpdateProjectValidationException(failures),
            GetProjectsQuery => CreateGetProjectsValidationException(failures),
            _ => new ValidationException(failures)
        };
    }

    private static ValidationException CreateProjectValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var firstFailure = failures[0];
        return new ValidationException(firstFailure.ErrorMessage, failures.Select(ToDetail));
    }

    private static ValidationException CreateUpdateProjectValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (failures.Any(failure => failure.PropertyName == nameof(UpdateProjectCommand.UpdateProject)))
            return new ValidationException("At least one field must be provided for update");

        var firstFailure = failures[0];
        return new ValidationException(firstFailure.ErrorMessage, failures.Select(ToDetail));
    }

    private static ValidationException CreateGetProjectsValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var firstFailure = failures[0];
        return new ValidationException(firstFailure.ErrorMessage);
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
