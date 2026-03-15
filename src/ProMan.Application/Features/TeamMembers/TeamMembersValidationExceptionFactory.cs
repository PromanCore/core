using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;
using ProMan.Application.Features.TeamMembers.Commands.UpdateTeamMember;

namespace ProMan.Application.Features.TeamMembers;

public static class TeamMembersValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
        where TRequest : notnull
    {
        return request switch
        {
            AddTeamMemberCommand => CreateAddTeamMemberValidationException(failures),
            UpdateTeamMemberCommand => CreateUpdateTeamMemberValidationException(failures),
            _ => new ValidationException(failures)
        };
    }

    private static ValidationException CreateAddTeamMemberValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (ContainsDuplicateSkillFailure(failures))
            return new ValidationException(
                "Duplicate skill names are not allowed for the same member",
                failures.Select(ToDetail));

        var firstFailure = failures[0];
        return new ValidationException(firstFailure.ErrorMessage, failures.Select(ToDetail));
    }

    private static ValidationException CreateUpdateTeamMemberValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (failures.Any(failure => failure.PropertyName == nameof(UpdateTeamMemberCommand.UpdateMember)))
            return new ValidationException("At least one field must be provided for update");

        if (ContainsDuplicateSkillFailure(failures))
            return new ValidationException(
                "Duplicate skill names are not allowed for the same member",
                failures.Select(ToDetail));

        var firstFailure = failures[0];
        return new ValidationException(firstFailure.ErrorMessage, failures.Select(ToDetail));
    }

    private static bool ContainsDuplicateSkillFailure(IEnumerable<ValidationFailure> failures)
    {
        return failures.Any(failure => failure.PropertyName == "skills"
                                       && failure.ErrorMessage.StartsWith("Duplicate skill name:", StringComparison.Ordinal));
    }

    private static ApiErrorDetail ToDetail(ValidationFailure failure)
    {
        return new ApiErrorDetail
        {
            Field = ToApiField(failure.PropertyName),
            Message = failure.ErrorMessage
        };
    }

    private static string ToApiField(string propertyName)
    {
        return string.IsNullOrEmpty(propertyName) || char.IsLower(propertyName[0])
            ? propertyName
            : char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
    }
}
