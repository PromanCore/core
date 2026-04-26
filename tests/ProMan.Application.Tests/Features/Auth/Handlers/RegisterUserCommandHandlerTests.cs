using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.Commands.Register;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class RegisterUserCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IOptions<SecuritySettings> _securitySettings = Options.Create(new SecuritySettings
    {
        BcryptCostFactor = 4 // Low for fast tests
    });

    private readonly RegisterUserCommandHandler _handler;

    public RegisterUserCommandHandlerTests()
    {
        _handler = new RegisterUserCommandHandler(_userRepository, _unitOfWork, _securitySettings);
    }

    [Fact]
    public async Task Handle_Given_ValidCommand_Should_CreateUserAndReturnDto()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "John@Example.COM",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };
        _userRepository.ExistsWithEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.Arg<User>());

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.FullName.Should().Be("John Doe");
        result.Email.Should().Be("john@example.com");
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_Given_ValidCommand_Should_NormalizeEmail()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "  John@Example.COM  ",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };
        _userRepository.ExistsWithEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.Arg<User>());

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Email.Should().Be("john@example.com");
    }

    [Fact]
    public async Task Handle_Given_ValidCommand_Should_HashPassword()
    {
        User? capturedUser = null;
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };
        _userRepository.ExistsWithEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                capturedUser = callInfo.Arg<User>();
                return capturedUser;
            });

        await _handler.Handle(command, CancellationToken.None);

        capturedUser.Should().NotBeNull();
        capturedUser!.PasswordHash.Should().NotBeEmpty();
        capturedUser.PasswordHash.Should().NotBe("StrongP@ss1");
        BCrypt.Net.BCrypt.Verify("StrongP@ss1", capturedUser.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Given_DuplicateEmail_Should_ThrowApiException()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "existing@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };
        _userRepository.ExistsWithEmailAsync("existing@example.com", Arg.Any<CancellationToken>())
            .Returns(true);

        var act = () => _handler.Handle(command, CancellationToken.None);

        var exception = await act.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task Handle_Given_ValidCommand_Should_CallSaveChanges()
    {
        var command = new RegisterUserCommand
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };
        _userRepository.ExistsWithEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.Arg<User>());

        await _handler.Handle(command, CancellationToken.None);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_ValidCommand_Should_TrimFullName()
    {
        var command = new RegisterUserCommand
        {
            FullName = "  John Doe  ",
            Email = "john@example.com",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1"
        };
        _userRepository.ExistsWithEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.Arg<User>());

        var result = await _handler.Handle(command, CancellationToken.None);

        result.FullName.Should().Be("John Doe");
    }
}
