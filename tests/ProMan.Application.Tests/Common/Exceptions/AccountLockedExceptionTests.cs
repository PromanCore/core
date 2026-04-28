using FluentAssertions;
using ProMan.Application.Common.Exceptions;

namespace ProMan.Application.Tests.Common.Exceptions;

public class AccountLockedExceptionTests
{
    [Fact]
    public void Constructor_Should_SetLockoutMinutesRemaining()
    {
        var ex = new AccountLockedException(15);

        ex.LockoutMinutesRemaining.Should().Be(15);
    }

    [Fact]
    public void Constructor_Should_FormatMessage()
    {
        var ex = new AccountLockedException(15);

        ex.Message.Should().Contain("15 minutes");
        ex.Message.Should().Contain("temporarily locked");
    }
}
