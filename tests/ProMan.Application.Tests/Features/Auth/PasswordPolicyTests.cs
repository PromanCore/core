using FluentAssertions;
using ProMan.Application.Features.Auth;

namespace ProMan.Application.Tests.Features.Auth;

public class PasswordPolicyTests
{
    [Fact]
    public void GetFailureMessage_Given_ValidPassword_Should_ReturnNull()
    {
        var result = PasswordPolicy.GetFailureMessage("StrongP@ss1");

        result.Should().BeNull();
    }

    [Fact]
    public void GetFailureMessage_Given_TooShortPassword_Should_ReturnLengthRequirement()
    {
        var result = PasswordPolicy.GetFailureMessage("Ab1!xyz");

        result.Should().Contain("8-128 characters");
    }

    [Fact]
    public void GetFailureMessage_Given_NoUppercase_Should_ReturnUppercaseRequirement()
    {
        var result = PasswordPolicy.GetFailureMessage("lowercase1!");

        result.Should().Contain("uppercase letter");
    }

    [Fact]
    public void GetFailureMessage_Given_NoLowercase_Should_ReturnLowercaseRequirement()
    {
        var result = PasswordPolicy.GetFailureMessage("UPPERCASE1!");

        result.Should().Contain("lowercase letter");
    }

    [Fact]
    public void GetFailureMessage_Given_NoDigit_Should_ReturnDigitRequirement()
    {
        var result = PasswordPolicy.GetFailureMessage("NoDigits!Abc");

        result.Should().Contain("digit");
    }

    [Fact]
    public void GetFailureMessage_Given_NoSpecialCharacter_Should_ReturnSpecialCharRequirement()
    {
        var result = PasswordPolicy.GetFailureMessage("NoSpecial1Abc");

        result.Should().Contain("special character");
    }

    [Fact]
    public void GetFailureMessage_Given_MultipleViolations_Should_ReturnAllMissingRequirements()
    {
        var result = PasswordPolicy.GetFailureMessage("short");

        result.Should().NotBeNull();
        result.Should().Contain("8-128 characters");
        result.Should().Contain("uppercase letter");
        result.Should().Contain("digit");
        result.Should().Contain("special character");
    }

    [Theory]
    [InlineData("Passw0rd!")]
    [InlineData("C0mpl3x#Pass")]
    [InlineData("MyP@ssw0rd")]
    [InlineData("Ab1!xxxx")]
    public void GetFailureMessage_Given_VariousValidPasswords_Should_ReturnNull(string password)
    {
        PasswordPolicy.GetFailureMessage(password).Should().BeNull();
    }

    [Fact]
    public void GetFailureMessage_Given_ExactlyMinLength_WithAllRequirements_Should_ReturnNull()
    {
        var result = PasswordPolicy.GetFailureMessage("Abcde1!x");

        result.Should().BeNull();
    }

    [Fact]
    public void GetFailureMessage_Given_EmptyPassword_Should_ReturnMultipleFailures()
    {
        var result = PasswordPolicy.GetFailureMessage(string.Empty);

        result.Should().NotBeNull();
        result.Should().Contain("8-128 characters");
    }
}
