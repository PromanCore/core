using FluentValidation;

namespace ProMan.Application.Features.Auth.Commands.ResetPassword;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("New password is required");

        RuleFor(x => x.ConfirmNewPassword)
            .NotEmpty()
            .WithMessage("Confirm new password is required");

        RuleFor(x => x)
            .Custom((command, context) =>
            {
                if (string.IsNullOrWhiteSpace(GetProvidedResetToken(command)))
                {
                    context.AddFailure(nameof(ResetPasswordCommand.ResetToken), "Reset token is required");
                }

                if (!string.IsNullOrWhiteSpace(command.NewPassword))
                {
                    var passwordFailureMessage = PasswordPolicy.GetFailureMessage(command.NewPassword);
                    if (passwordFailureMessage is not null)
                    {
                        context.AddFailure(nameof(ResetPasswordCommand.NewPassword), passwordFailureMessage);
                    }
                }

                if (!string.IsNullOrWhiteSpace(command.NewPassword)
                    && !string.IsNullOrWhiteSpace(command.ConfirmNewPassword)
                    && !string.Equals(command.NewPassword, command.ConfirmNewPassword, StringComparison.Ordinal))
                {
                    context.AddFailure(nameof(ResetPasswordCommand.ConfirmNewPassword),
                        "Password and confirmation do not match");
                }
            });
    }

    private static string GetProvidedResetToken(ResetPasswordCommand command)
    {
        return string.IsNullOrWhiteSpace(command.ResetToken)
            ? command.Token
            : command.ResetToken;
    }
}
