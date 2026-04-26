using FluentAssertions;
using FluentValidation.TestHelper;
using ProMan.Application.Features.Auth.Commands.ChangePassword;

namespace ProMan.Application.Tests.Features.Auth.Validators;

public class ChangePasswordCommandValidatorTests
{
    private readonly ChangePasswordCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Given_ValidCommand_Should_HaveNoErrors()
    {
        var command = new ChangePasswordCommand
        {
            CurrentPassword = "OldP@ss1",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_EmptyCurrentPassword_Should_HaveError()
    {
        var command = new ChangePasswordCommand
        {
            CurrentPassword = "",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.CurrentPassword);
    }

    [Fact]
    public async Task Validate_Given_SameOldAndNewPassword_Should_HaveError()
    {
        var command = new ChangePasswordCommand
        {
            CurrentPassword = "StrongP@ss1",
            NewPassword = "StrongP@ss1",
            ConfirmNewPassword = "StrongP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "New password must be different from your current password");
    }

    [Fact]
    public async Task Validate_Given_WeakNewPassword_Should_HaveError()
    {
        var command = new ChangePasswordCommand
        {
            CurrentPassword = "OldP@ss1",
            NewPassword = "weak",
            ConfirmNewPassword = "weak"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
    }

    [Fact]
    public async Task Validate_Given_MismatchedConfirmation_Should_HaveError()
    {
        var command = new ChangePasswordCommand
        {
            CurrentPassword = "OldP@ss1",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "DifferentP@ss1!"
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "New password and confirmation do not match");
    }
}
