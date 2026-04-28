using FluentAssertions;
using FluentValidation.TestHelper;
using ProMan.Application.Features.Notes.Commands.AddFollowUpNote;

namespace ProMan.Application.Tests.Features.Notes.Validators;

public class AddFollowUpNoteCommandValidatorTests
{
    private readonly AddFollowUpNoteCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Given_ValidCommand_Should_HaveNoErrors()
    {
        var command = new AddFollowUpNoteCommand
        {
            Title = "Sprint 3 Retrospective",
            Content = "Alex demonstrated strong leadership during the sprint."
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_MissingContent_Should_HaveError()
    {
        var command = new AddFollowUpNoteCommand
        {
            Title = "Sprint 3 Retrospective",
            Content = "   "
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(AddFollowUpNoteCommand.Content)
            && error.ErrorMessage == "Note content is required");
    }

    [Fact]
    public async Task Validate_Given_ContentTooLong_Should_HaveError()
    {
        var command = new AddFollowUpNoteCommand
        {
            Content = new string('a', 5001)
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(AddFollowUpNoteCommand.Content)
            && error.ErrorMessage == "Note content must not exceed 5000 characters");
    }

    [Fact]
    public async Task Validate_Given_TitleTooLong_Should_HaveError()
    {
        var command = new AddFollowUpNoteCommand
        {
            Title = new string('a', 201),
            Content = "Strong sprint performance."
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(AddFollowUpNoteCommand.Title)
            && error.ErrorMessage == "Note title must not exceed 200 characters");
    }
}
