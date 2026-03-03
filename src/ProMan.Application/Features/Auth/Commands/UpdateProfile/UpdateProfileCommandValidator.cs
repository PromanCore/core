using FluentValidation;

namespace ProMan.Application.Features.Auth.Commands.UpdateProfile;

public class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x)
            .Custom((command, context) =>
            {
                var hasFullName = !string.IsNullOrWhiteSpace(command.FullName);
                var hasEmail = !string.IsNullOrWhiteSpace(command.Email);

                if (!hasFullName && !hasEmail)
                    context.AddFailure("updateProfile", "At least one field must be provided for update");
            });

        RuleFor(x => x.FullName)
            .Must(fullName => fullName is null || fullName.Trim().Length is >= 2 and <= 100)
            .When(x => !string.IsNullOrWhiteSpace(x.FullName))
            .WithMessage("Full name must be between 2 and 100 characters");

        RuleFor(x => x.Email)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Please provide a valid email address");
    }
}
