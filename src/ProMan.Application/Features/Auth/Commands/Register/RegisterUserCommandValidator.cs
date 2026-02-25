using FluentValidation;

namespace ProMan.Application.Features.Auth.Commands.Register;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required");

        RuleFor(x => x.FullName)
            .Must(fullName => fullName.Trim().Length is >= 2 and <= 100)
            .When(x => !string.IsNullOrWhiteSpace(x.FullName))
            .WithMessage("Full name must be between 2 and 100 characters");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required");

        RuleFor(x => x.Email)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Please provide a valid email address");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required");

        RuleFor(x => x.Password)
            .Custom((password, context) =>
            {
                if (string.IsNullOrWhiteSpace(password))
                    return;

                var passwordFailureMessage = PasswordPolicy.GetFailureMessage(password);
                if (passwordFailureMessage is not null)
                    context.AddFailure(nameof(RegisterUserCommand.Password), passwordFailureMessage);
            });

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty().WithMessage("Confirm password is required");

        RuleFor(x => x)
            .Custom((command, context) =>
            {
                if (string.IsNullOrWhiteSpace(command.Password) || string.IsNullOrWhiteSpace(command.ConfirmPassword))
                    return;

                if (!string.Equals(command.Password, command.ConfirmPassword, StringComparison.Ordinal))
                {
                    context.AddFailure(nameof(RegisterUserCommand.ConfirmPassword), "Password and confirmation do not match");
                }
            });
    }
}
