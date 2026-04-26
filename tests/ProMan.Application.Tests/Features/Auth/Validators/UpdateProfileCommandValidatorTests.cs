using FluentAssertions;
using FluentValidation.TestHelper;
using ProMan.Application.Features.Auth.Commands.UpdateProfile;

namespace ProMan.Application.Tests.Features.Auth.Validators;

public class UpdateProfileCommandValidatorTests
{
    private readonly UpdateProfileCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Given_ValidFullNameOnly_Should_HaveNoErrors()
    {
        var command = new UpdateProfileCommand { FullName = "New Name" };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_ValidEmailOnly_Should_HaveNoErrors()
    {
        var command = new UpdateProfileCommand { Email = "new@example.com" };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_NoFieldsProvided_Should_HaveError()
    {
        var command = new UpdateProfileCommand();

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "At least one field must be provided for update");
    }

    [Fact]
    public async Task Validate_Given_TooShortFullName_Should_HaveError()
    {
        var command = new UpdateProfileCommand { FullName = "A" };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.FullName);
    }

    [Fact]
    public async Task Validate_Given_InvalidEmail_Should_HaveError()
    {
        var command = new UpdateProfileCommand { Email = "not-valid" };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }
}
