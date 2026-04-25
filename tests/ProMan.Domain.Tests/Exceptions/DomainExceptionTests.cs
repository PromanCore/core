using FluentAssertions;
using ProMan.Domain.Exceptions;

namespace ProMan.Domain.Tests.Exceptions;

public class DomainExceptionTests
{
    [Fact]
    public void Constructor_WithMessage_ShouldSetMessage()
    {
        var exception = new DomainException("Something went wrong");

        exception.Message.Should().Be("Something went wrong");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithMessageAndInnerException_ShouldSetBoth()
    {
        var inner = new InvalidOperationException("inner error");
        var exception = new DomainException("outer error", inner);

        exception.Message.Should().Be("outer error");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void DomainException_ShouldBeException()
    {
        var exception = new DomainException("test");

        exception.Should().BeAssignableTo<Exception>();
    }
}
