using FluentValidation;

namespace ProMan.Application.Features.Auth.Commands.DeleteAccount;

public class DeleteAccountCommandValidator : AbstractValidator<DeleteAccountCommand>
{
    public DeleteAccountCommandValidator()
    {
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required");

        RuleFor(x => x.ConfirmationPhrase)
            .NotEmpty().WithMessage("Confirmation phrase is required");

        RuleFor(x => x.ConfirmationPhrase)
            .Equal("DELETE MY ACCOUNT")
            .When(x => !string.IsNullOrWhiteSpace(x.ConfirmationPhrase))
            .WithMessage("Please type 'DELETE MY ACCOUNT' to confirm");
    }
}
