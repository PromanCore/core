using FluentValidation;

namespace ProMan.Application.Features.Notes.Commands.AddFollowUpNote;

public class AddFollowUpNoteCommandValidator : AbstractValidator<AddFollowUpNoteCommand>
{
    public AddFollowUpNoteCommandValidator()
    {
        RuleFor(command => command.Title)
            .Must(title => title is null || title.Trim().Length <= 200)
            .WithMessage("Note title must not exceed 200 characters");

        RuleFor(command => command.Content)
            .Custom((content, context) =>
            {
                if (string.IsNullOrWhiteSpace(content))
                {
                    context.AddFailure(nameof(AddFollowUpNoteCommand.Content), "Note content is required");
                    return;
                }

                if (content.Trim().Length > 5000)
                    context.AddFailure(nameof(AddFollowUpNoteCommand.Content), "Note content must not exceed 5000 characters");
            });
    }
}
