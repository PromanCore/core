using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.Commands.ChangePassword;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class ChangePasswordCommandHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ChangePasswordCommandHandler _handler;
    private readonly User _testUser;

    public ChangePasswordCommandHandlerTests()
    {
        var securitySettings = Options.Create(new SecuritySettings { BcryptCostFactor = 4 });
        _handler = new ChangePasswordCommandHandler(
            _currentUserService, _userRepository, _refreshTokenRepository, _unitOfWork, securitySettings);

        _testUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldP@ss1", 4)
        };
        _currentUserService.UserId.Returns(_testUser.Id);
    }

    [Fact]
    public async Task Handle_Given_ValidRequest_Should_ChangePasswordAndRevokeTokens()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);

        var command = new ChangePasswordCommand
        {
            CurrentPassword = "OldP@ss1",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Message.Should().Contain("Password changed successfully");
        BCrypt.Net.BCrypt.Verify("NewP@ss1!", _testUser.PasswordHash).Should().BeTrue();
        await _refreshTokenRepository.Received(1).RevokeAllForUserAsync(_testUser.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_UnauthenticatedUser_Should_ThrowUnauthorizedException()
    {
        _currentUserService.UserId.Returns((Guid?)null);

        var command = new ChangePasswordCommand
        {
            CurrentPassword = "OldP@ss1",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Handle_Given_WrongCurrentPassword_Should_ThrowUnauthorizedException()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);

        var command = new ChangePasswordCommand
        {
            CurrentPassword = "WrongPassword1!",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("Current password is incorrect");
    }

    [Fact]
    public async Task Handle_Given_UserNotFound_Should_ThrowApiException()
    {
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var command = new ChangePasswordCommand
        {
            CurrentPassword = "OldP@ss1",
            NewPassword = "NewP@ss1!",
            ConfirmNewPassword = "NewP@ss1!"
        };

        var act = () => _handler.Handle(command, CancellationToken.None);
        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(404);
    }
}
