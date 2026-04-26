using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.Commands.RequestPasswordReset;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class RequestPasswordResetCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository = Substitute.For<IPasswordResetTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IEmailService _emailService = Substitute.For<IEmailService>();
    private readonly RequestPasswordResetCommandHandler _handler;

    public RequestPasswordResetCommandHandlerTests()
    {
        var securitySettings = Options.Create(new SecuritySettings
        {
            PasswordResetRateLimitSeconds = 120,
            PasswordResetTokenExpirationMinutes = 15
        });
        _handler = new RequestPasswordResetCommandHandler(
            _userRepository,
            _passwordResetTokenRepository,
            _unitOfWork,
            _emailService,
            NullLogger<RequestPasswordResetCommandHandler>.Instance,
            securitySettings);
    }

    [Fact]
    public async Task Handle_Given_ExistingUser_Should_SendEmailAndReturnGenericMessage()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "test@example.com" };
        _passwordResetTokenRepository.HasRecentRequestForEmailAsync("test@example.com", 120, Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(user);

        var command = new RequestPasswordResetCommand { Email = "test@example.com" };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Message.Should().Contain("If an account with this email exists");
        await _emailService.Received(1).SendPasswordResetEmailAsync(user.Email, Arg.Any<string>());
        await _passwordResetTokenRepository.Received(1).AddAsync(Arg.Any<PasswordResetToken>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_NonExistentUser_Should_ReturnSameGenericMessage()
    {
        _passwordResetTokenRepository.HasRecentRequestForEmailAsync(Arg.Any<string>(), 120, Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var command = new RequestPasswordResetCommand { Email = "unknown@example.com" };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Message.Should().Contain("If an account with this email exists");
        await _emailService.DidNotReceive().SendPasswordResetEmailAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Given_RateLimited_Should_ThrowApiException()
    {
        _passwordResetTokenRepository.HasRecentRequestForEmailAsync("test@example.com", 120, Arg.Any<CancellationToken>())
            .Returns(true);

        var command = new RequestPasswordResetCommand { Email = "test@example.com" };
        var act = () => _handler.Handle(command, CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(429);
    }

    [Fact]
    public async Task Handle_Given_ExistingUser_Should_InvalidatePreviousTokens()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "test@example.com" };
        _passwordResetTokenRepository.HasRecentRequestForEmailAsync("test@example.com", 120, Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(user);

        var command = new RequestPasswordResetCommand { Email = "test@example.com" };
        await _handler.Handle(command, CancellationToken.None);

        await _passwordResetTokenRepository.Received(1).InvalidateAllForUserAsync(user.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_EmailSendingFails_Should_ReturnGenericMessage()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "test@example.com" };
        _passwordResetTokenRepository.HasRecentRequestForEmailAsync("test@example.com", 120, Arg.Any<CancellationToken>())
            .Returns(false);
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(user);
        _emailService.SendPasswordResetEmailAsync(user.Email, Arg.Any<string>())
            .Returns(Task.FromException(new InvalidOperationException("SMTP unavailable")));

        var command = new RequestPasswordResetCommand { Email = "test@example.com" };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Message.Should().Contain("If an account with this email exists");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
