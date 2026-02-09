using FluentValidation;

namespace ProMan.Application.Features.Auth.Commands.RequestPasswordReset;

public class RequestPasswordResetCommandValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetCommandValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please provide a valid email address")
            .EmailAddress().WithMessage("Please provide a valid email address");
    }
}
