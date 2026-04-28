using FluentAssertions;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;

namespace ProMan.Application.Tests.Common.Exceptions;

public class ApiExceptionTests
{
    [Fact]
    public void Constructor_Given_StatusCodeAndMessage_Should_SetProperties()
    {
        var ex = new ApiException(404, "Not found");

        ex.StatusCode.Should().Be(404);
        ex.Code.Should().Be(404);
        ex.Message.Should().Be("Not found");
        ex.Details.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_Given_DetailsAndCode_Should_SetAllProperties()
    {
        var details = new[] { new ApiErrorDetail { Field = "email", Message = "invalid" } };
        var ex = new ApiException(400, "Validation failed", details, code: 4001);

        ex.StatusCode.Should().Be(400);
        ex.Code.Should().Be(4001);
        ex.Details.Should().HaveCount(1);
        ex.Details[0].Field.Should().Be("email");
    }

    [Fact]
    public void Constructor_Given_InnerException_Should_SetInnerException()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new ApiException(500, "Server error", innerException: inner);

        ex.InnerException.Should().BeSameAs(inner);
    }
}
