using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using NSubstitute;
using ProMan.Application.Common.Behaviors;
using ProMan.Application.Features.Auth.Commands.Login;
using ProMan.Application.Features.Auth.DTOs;
using ValidationException = ProMan.Application.Common.Exceptions.ValidationException;

namespace ProMan.Application.Tests.Common.Behaviors;

public class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_Given_NoValidators_Should_CallNext()
    {
        var validators = Enumerable.Empty<IValidator<LoginCommand>>();
        var behavior = new ValidationBehavior<LoginCommand, LoginResponseDto>(validators);
        var next = Substitute.For<RequestHandlerDelegate<LoginResponseDto>>();
        var expectedResponse = new LoginResponseDto { AccessToken = "token" };
        next().Returns(expectedResponse);

        var result = await behavior.Handle(new LoginCommand(), next, CancellationToken.None);

        result.Should().BeSameAs(expectedResponse);
        await next.Received(1)();
    }

    [Fact]
    public async Task Handle_Given_PassingValidation_Should_CallNext()
    {
        var validator = Substitute.For<IValidator<LoginCommand>>();
        validator.ValidateAsync(Arg.Any<ValidationContext<LoginCommand>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult());
        var behavior = new ValidationBehavior<LoginCommand, LoginResponseDto>(new[] { validator });
        var next = Substitute.For<RequestHandlerDelegate<LoginResponseDto>>();
        next().Returns(new LoginResponseDto());

        await behavior.Handle(new LoginCommand(), next, CancellationToken.None);

        await next.Received(1)();
    }

    [Fact]
    public async Task Handle_Given_FailingValidation_Should_ThrowValidationException()
    {
        var validator = Substitute.For<IValidator<LoginCommand>>();
        validator.ValidateAsync(Arg.Any<ValidationContext<LoginCommand>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult(new[]
            {
                new ValidationFailure("Email", "Email is required")
            }));
        var behavior = new ValidationBehavior<LoginCommand, LoginResponseDto>(new[] { validator });
        var next = Substitute.For<RequestHandlerDelegate<LoginResponseDto>>();

        var act = () => behavior.Handle(new LoginCommand(), next, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        await next.DidNotReceive()();
    }
}
