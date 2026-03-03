using FluentValidation;

namespace ProMan.Application.Features.Auth.Commands.ChangePassword;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage("Current password is required");

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("New password is required");

        RuleFor(x => x.ConfirmNewPassword)
            .NotEmpty()
            .WithMessage("Confirm new password is required");

        RuleFor(x => x)
            .Custom((command, context) =>
            {
                if (!string.IsNullOrWhiteSpace(command.CurrentPassword)
                    && !string.IsNullOrWhiteSpace(command.NewPassword)
                    && string.Equals(command.CurrentPassword, command.NewPassword, StringComparison.Ordinal))
                {
                    context.AddFailure(nameof(ChangePasswordCommand.NewPassword),
                        "New password must be different from your current password");
                }

                if (!string.IsNullOrWhiteSpace(command.NewPassword))
                {
                    var passwordFailureMessage = PasswordPolicy.GetFailureMessage(command.NewPassword);
                    if (passwordFailureMessage is not null)
                    {
                        context.AddFailure(nameof(ChangePasswordCommand.NewPassword), passwordFailureMessage);
                    }
                }

                if (!string.IsNullOrWhiteSpace(command.NewPassword)
                    && !string.IsNullOrWhiteSpace(command.ConfirmNewPassword)
                    && !string.Equals(command.NewPassword, command.ConfirmNewPassword, StringComparison.Ordinal))
                {
                    context.AddFailure(nameof(ChangePasswordCommand.ConfirmNewPassword),
                        "New password and confirmation do not match");
                }
            });
    }
}
