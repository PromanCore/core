using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.Commands.ResetPassword;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class ResetPasswordCommandHandlerTests
{
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository = Substitute.For<IPasswordResetTokenRepository>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ResetPasswordCommandHandler _handler;
    private readonly User _testUser;

    public ResetPasswordCommandHandlerTests()
    {
        var securitySettings = Options.Create(new SecuritySettings { BcryptCostFactor = 4 });
        _handler = new ResetPasswordCommandHandler(
            _passwordResetTokenRepository, _userRepository, _refreshTokenRepository, _unitOfWork, securitySettings);

        _testUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPassword1!", 4),
            FailedLoginAttempts = 3,
            AccountLockedUntil = DateTime.UtcNow.AddMinutes(15)
        };
    }

    [Fact]
    public async Task Handle_Given_ValidToken_Should_ResetPasswordAndClearLockout()
    {
        var resetToken = new PasswordResetToken
        {
            UserId = _testUser.Id,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        };
        _passwordResetTokenRepository.FindByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(resetToken);
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);

        var command = new ResetPasswordCommand
        {
            ResetToken = "valid-token",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Message.Should().Contain("reset successfully");
        BCrypt.Net.BCrypt.Verify("NewP@ss1!", _testUser.PasswordHash).Should().BeTrue();
        _testUser.FailedLoginAttempts.Should().Be(0);
        _testUser.AccountLockedUntil.Should().BeNull();
        resetToken.IsUsed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Given_InvalidToken_Should_ThrowApiException()
    {
        _passwordResetTokenRepository.FindByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((PasswordResetToken?)null);

        var command = new ResetPasswordCommand
        {
            ResetToken = "invalid",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };
        var act = () => _handler.Handle(command, CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task Handle_Given_ExpiredToken_Should_ThrowApiException()
    {
        var expiredToken = new PasswordResetToken
        {
            UserId = _testUser.Id,
            ExpiresAt = DateTime.UtcNow.AddMinutes(-5),
            IsUsed = false
        };
        _passwordResetTokenRepository.FindByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(expiredToken);

        var command = new ResetPasswordCommand
        {
            ResetToken = "expired-token",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ApiException>();
    }

    [Fact]
    public async Task Handle_Given_ValidToken_Should_RevokeAllRefreshTokens()
    {
        var resetToken = new PasswordResetToken
        {
            UserId = _testUser.Id,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        };
        _passwordResetTokenRepository.FindByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(resetToken);
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);

        var command = new ResetPasswordCommand
        {
            ResetToken = "valid-token",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };
        await _handler.Handle(command, CancellationToken.None);

        await _refreshTokenRepository.Received(1).RevokeAllForUserAsync(_testUser.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_UserNotFound_Should_ThrowApiException()
    {
        var resetToken = new PasswordResetToken
        {
            UserId = Guid.NewGuid(),
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        };
        _passwordResetTokenRepository.FindByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(resetToken);
        _userRepository.GetByIdAsync(resetToken.UserId, Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var command = new ResetPasswordCommand
        {
            ResetToken = "valid-token",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };
        var act = () => _handler.Handle(command, CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(400);
    }
}
