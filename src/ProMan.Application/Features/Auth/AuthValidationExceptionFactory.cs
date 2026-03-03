using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Auth.Commands.ChangePassword;
using ProMan.Application.Features.Auth.Commands.DeleteAccount;
using ProMan.Application.Features.Auth.Commands.Login;
using ProMan.Application.Features.Auth.Commands.Logout;
using ProMan.Application.Features.Auth.Commands.RefreshToken;
using ProMan.Application.Features.Auth.Commands.RequestPasswordReset;
using ProMan.Application.Features.Auth.Commands.Register;
using ProMan.Application.Features.Auth.Commands.ResetPassword;
using ProMan.Application.Features.Auth.Commands.UpdateProfile;

namespace ProMan.Application.Features.Auth;

public static class AuthValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
        where TRequest : notnull
    {
        return request switch
        {
            RegisterUserCommand => CreateRegisterValidationException(failures),
            LoginCommand => new ValidationException("Email and password are required"),
            RefreshTokenCommand => new ValidationException("Refresh token is required"),
            LogoutCommand => new ValidationException("Refresh token is required"),
            DeleteAccountCommand => CreateDeleteAccountValidationException(failures),
            UpdateProfileCommand => CreateUpdateProfileValidationException(failures),
            ChangePasswordCommand => CreateChangePasswordValidationException(failures),
            RequestPasswordResetCommand => CreateForgotPasswordValidationException(failures),
            ResetPasswordCommand => CreateResetPasswordValidationException(failures),
            _ => new ValidationException(failures)
        };
    }

    private static ValidationException CreateRegisterValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var missingFieldDetails = failures
            .Where(failure => failure.PropertyName is nameof(RegisterUserCommand.FullName)
                or nameof(RegisterUserCommand.Email)
                or nameof(RegisterUserCommand.Password)
                or nameof(RegisterUserCommand.ConfirmPassword))
            .Where(failure => failure.ErrorMessage.EndsWith("is required", StringComparison.Ordinal))
            .Select(ToDetail)
            .ToArray();

        if (missingFieldDetails.Length > 0)
        {
            return new ValidationException(
                "All fields are required: fullName, email, password, confirmPassword",
                missingFieldDetails);
        }

        var emailFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(RegisterUserCommand.Email));
        if (emailFailure is not null)
        {
            return new ValidationException(
                "Please provide a valid email address",
                new[] { ToDetail(emailFailure) });
        }

        var fullNameFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(RegisterUserCommand.FullName));
        if (fullNameFailure is not null)
        {
            return new ValidationException(
                "Full name must be between 2 and 100 characters",
                new[] { ToDetail(fullNameFailure) });
        }

        var confirmPasswordFailure = failures.FirstOrDefault(
            failure => failure.PropertyName == nameof(RegisterUserCommand.ConfirmPassword));
        if (confirmPasswordFailure is not null)
        {
            return new ValidationException(
                "Password and confirmation do not match",
                new[] { ToDetail(confirmPasswordFailure) });
        }

        var passwordFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(RegisterUserCommand.Password));
        if (passwordFailure is not null)
        {
            return new ValidationException(
                "Password does not meet strength requirements",
                new[] { ToDetail(passwordFailure) });
        }

        return new ValidationException(failures);
    }

    private static ValidationException CreateDeleteAccountValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var hasPasswordRequiredError = failures.Any(
            failure => failure.PropertyName == nameof(DeleteAccountCommand.Password)
                       && failure.ErrorMessage == "Password is required");
        var hasConfirmationRequiredError = failures.Any(
            failure => failure.PropertyName == nameof(DeleteAccountCommand.ConfirmationPhrase)
                       && failure.ErrorMessage == "Confirmation phrase is required");

        if (hasPasswordRequiredError || hasConfirmationRequiredError)
        {
            return new ValidationException("Password and confirmation phrase are required");
        }

        var confirmationFailure = failures.FirstOrDefault(
            failure => failure.PropertyName == nameof(DeleteAccountCommand.ConfirmationPhrase));
        if (confirmationFailure is not null)
        {
            return new ValidationException(
                "Please type 'DELETE MY ACCOUNT' to confirm",
                new[] { ToDetail(confirmationFailure) });
        }

        return new ValidationException(failures);
    }

    private static ValidationException CreateUpdateProfileValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (failures.Any(failure => failure.ErrorMessage == "At least one field must be provided for update"))
            return new ValidationException("At least one field must be provided for update");

        var emailFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(UpdateProfileCommand.Email));
        if (emailFailure is not null)
        {
            return new ValidationException(
                "Please provide a valid email address",
                new[] { ToDetail(emailFailure) });
        }

        var fullNameFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(UpdateProfileCommand.FullName));
        if (fullNameFailure is not null)
        {
            return new ValidationException(
                "Full name must be between 2 and 100 characters",
                new[] { ToDetail(fullNameFailure) });
        }

        return new ValidationException(failures);
    }

    private static ValidationException CreateChangePasswordValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var hasRequiredErrors = failures.Any(failure => failure.PropertyName is nameof(ChangePasswordCommand.CurrentPassword)
            or nameof(ChangePasswordCommand.NewPassword)
            or nameof(ChangePasswordCommand.ConfirmNewPassword)
            && failure.ErrorMessage.EndsWith("is required", StringComparison.Ordinal));

        if (hasRequiredErrors)
            return new ValidationException("All fields are required: currentPassword, newPassword, confirmNewPassword");

        var confirmationFailure = failures.FirstOrDefault(
            failure => failure.PropertyName == nameof(ChangePasswordCommand.ConfirmNewPassword));
        if (confirmationFailure is not null)
        {
            return new ValidationException(
                "New password and confirmation do not match",
                new[] { ToDetail(confirmationFailure) });
        }

        var samePasswordFailure = failures.FirstOrDefault(
            failure => failure.PropertyName == nameof(ChangePasswordCommand.NewPassword)
                       && failure.ErrorMessage == "New password must be different from your current password");
        if (samePasswordFailure is not null)
        {
            return new ValidationException(
                "New password must be different from your current password",
                new[] { ToDetail(samePasswordFailure) });
        }

        var passwordFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(ChangePasswordCommand.NewPassword));
        if (passwordFailure is not null)
        {
            return new ValidationException(
                "Password does not meet strength requirements",
                new[] { ToDetail(passwordFailure) });
        }

        return new ValidationException(failures);
    }

    private static ValidationException CreateForgotPasswordValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var emailFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(RequestPasswordResetCommand.Email));
        if (emailFailure is not null)
        {
            return new ValidationException(
                "Please provide a valid email address",
                new[] { ToDetail(emailFailure) });
        }

        return new ValidationException(failures);
    }

    private static ValidationException CreateResetPasswordValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        var hasRequiredErrors = failures.Any(failure => failure.PropertyName is nameof(ResetPasswordCommand.ResetToken)
            or nameof(ResetPasswordCommand.NewPassword)
            or nameof(ResetPasswordCommand.ConfirmNewPassword)
            && failure.ErrorMessage.EndsWith("is required", StringComparison.Ordinal));

        if (hasRequiredErrors)
            return new ValidationException("All fields are required: resetToken, newPassword, confirmNewPassword");

        var confirmationFailure = failures.FirstOrDefault(
            failure => failure.PropertyName == nameof(ResetPasswordCommand.ConfirmNewPassword));
        if (confirmationFailure is not null)
        {
            return new ValidationException(
                "Password and confirmation do not match",
                new[] { ToDetail(confirmationFailure) });
        }

        var passwordFailure = failures.FirstOrDefault(failure => failure.PropertyName == nameof(ResetPasswordCommand.NewPassword));
        if (passwordFailure is not null)
        {
            return new ValidationException(
                "Password does not meet strength requirements",
                new[] { ToDetail(passwordFailure) });
        }

        return new ValidationException(failures);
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
