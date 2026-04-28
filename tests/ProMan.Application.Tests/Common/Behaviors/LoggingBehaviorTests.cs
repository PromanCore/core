using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;
using ProMan.Application.Common.Behaviors;
using ProMan.Application.Features.Auth.Commands.Login;
using ProMan.Application.Features.Auth.DTOs;

namespace ProMan.Application.Tests.Common.Behaviors;

public class LoggingBehaviorTests
{
    [Fact]
    public async Task Handle_Should_CallNextAndReturnResponse()
    {
        var logger = Substitute.For<ILogger<LoggingBehavior<LoginCommand, LoginResponseDto>>>();
        var behavior = new LoggingBehavior<LoginCommand, LoginResponseDto>(logger);
        var next = Substitute.For<RequestHandlerDelegate<LoginResponseDto>>();
        var expectedResponse = new LoginResponseDto { AccessToken = "test-token" };
        next().Returns(expectedResponse);

        var result = await behavior.Handle(new LoginCommand(), next, CancellationToken.None);

        result.Should().BeSameAs(expectedResponse);
        await next.Received(1)();
    }

    [Fact]
    public async Task Handle_Should_LogRequestHandling()
    {
        var logger = Substitute.For<ILogger<LoggingBehavior<LoginCommand, LoginResponseDto>>>();
        var behavior = new LoggingBehavior<LoginCommand, LoginResponseDto>(logger);
        var next = Substitute.For<RequestHandlerDelegate<LoginResponseDto>>();
        next().Returns(new LoginResponseDto());

        await behavior.Handle(new LoginCommand(), next, CancellationToken.None);

        logger.ReceivedWithAnyArgs(2).Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception?>(),
            Arg.Any<Func<object, Exception?, string>>());
    }
}
