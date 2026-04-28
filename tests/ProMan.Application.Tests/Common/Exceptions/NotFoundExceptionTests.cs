using FluentAssertions;
using ProMan.Application.Common.Exceptions;

namespace ProMan.Application.Tests.Common.Exceptions;

public class NotFoundExceptionTests
{
    [Fact]
    public void Constructor_Given_NameAndKey_Should_FormatMessage()
    {
        var id = Guid.NewGuid();
        var ex = new NotFoundException("User", id);

        ex.Message.Should().Contain("User");
        ex.Message.Should().Contain(id.ToString());
    }

    [Fact]
    public void Constructor_Given_Message_Should_SetMessage()
    {
        var ex = new NotFoundException("Custom not found message");

        ex.Message.Should().Be("Custom not found message");
    }
}
