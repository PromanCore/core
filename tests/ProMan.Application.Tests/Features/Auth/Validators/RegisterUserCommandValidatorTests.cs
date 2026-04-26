using FluentAssertions;
using FluentValidation.TestHelper;
using ProMan.Application.Features.Auth.Commands.Register;

namespace ProMan.Application.Tests.Features.Auth.Validators;

public class RegisterUserCommandValidatorTests
{
    private readonly RegisterUserCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Given_ValidCommand_Should_HaveNoErrors()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_EmptyFullName_Should_HaveError()
    {
        var command = new RegisterUserCommand
        {
            FullName = "",
            Email = "john@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.FullName)
            .WithErrorMessage("Full name is required");
    }

    [Fact]
    public async Task Validate_Given_TooShortFullName_Should_HaveError()
    {
        var command = new RegisterUserCommand
        {
            FullName = "J",
            Email = "john@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.FullName);
    }

    [Fact]
    public async Task Validate_Given_EmptyEmail_Should_HaveError()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public async Task Validate_Given_InvalidEmail_Should_HaveError()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "not-an-email",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public async Task Validate_Given_WeakPassword_Should_HaveError()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "weak",
            ConfirmPassword = "weak"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public async Task Validate_Given_MismatchedPasswords_Should_HaveError()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "DifferentP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(e => e.ErrorMessage == "Password and confirmation do not match");
    }

    [Fact]
    public async Task Validate_Given_EmptyPassword_Should_HaveError()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "",
            ConfirmPassword = "StrongP@ss1"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password is required");
    }
}
