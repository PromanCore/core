using FluentAssertions;
using FluentValidation.TestHelper;
using ProMan.Application.Features.Auth.Commands.DeleteAccount;

namespace ProMan.Application.Tests.Features.Auth.Validators;

public class DeleteAccountCommandValidatorTests
{
    private readonly DeleteAccountCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Given_ValidCommand_Should_HaveNoErrors()
    {
        var command = new DeleteAccountCommand
        {
            Password = "StrongP@ss1",
            ConfirmationPhrase = "DELETE MY ACCOUNT"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_EmptyPassword_Should_HaveError()
    {
        var command = new DeleteAccountCommand
        {
            Password = "",
            ConfirmationPhrase = "DELETE MY ACCOUNT"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public async Task Validate_Given_WrongConfirmationPhrase_Should_HaveError()
    {
        var command = new DeleteAccountCommand
        {
            Password = "StrongP@ss1",
            ConfirmationPhrase = "wrong phrase"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.ConfirmationPhrase);
    }

    [Fact]
    public async Task Validate_Given_EmptyConfirmationPhrase_Should_HaveError()
    {
        var command = new DeleteAccountCommand
        {
            Password = "StrongP@ss1",
            ConfirmationPhrase = ""
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.ConfirmationPhrase)
            .WithErrorMessage("Confirmation phrase is required");
    }
}
