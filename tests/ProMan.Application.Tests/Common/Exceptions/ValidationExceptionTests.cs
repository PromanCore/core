using FluentAssertions;
using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;

namespace ProMan.Application.Tests.Common.Exceptions;

public class ValidationExceptionTests
{
    [Fact]
    public void DefaultConstructor_ShouldHaveEmptyDetails()
    {
        var exception = new ValidationException();

        exception.Message.Should().Be(ValidationException.DefaultMessage);
        exception.Details.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithMessageAndDetails_ShouldStoreContractShape()
    {
        var details = new[]
        {
            new ApiErrorDetail
            {
                Field = "email",
                Message = "Email is required"
            }
        };

        var exception = new ValidationException("Email and password are required", details);

        exception.Message.Should().Be("Email and password are required");
        exception.Details.Should().BeEquivalentTo(details);
    }

    [Fact]
    public void Constructor_WithFailures_ShouldConvertFailuresToApiErrorDetails()
    {
        var failures = new List<ValidationFailure>
        {
            new("Name", "Name is required"),
            new("Email", "Email is invalid")
        };

        var exception = new ValidationException(failures);

        exception.Message.Should().Be(ValidationException.DefaultMessage);
        exception.Details.Should().HaveCount(2);
        exception.Details.Should().ContainEquivalentOf(new ApiErrorDetail
        {
            Field = "name",
            Message = "Name is required"
        });
        exception.Details.Should().ContainEquivalentOf(new ApiErrorDetail
        {
            Field = "email",
            Message = "Email is invalid"
        });
    }
}
