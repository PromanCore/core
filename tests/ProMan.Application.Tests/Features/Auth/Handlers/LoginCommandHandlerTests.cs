using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.Commands.Login;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class LoginCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IFailedLoginAttemptRepository _failedLoginAttemptRepository = Substitute.For<IFailedLoginAttemptRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IJwtTokenService _jwtTokenService = Substitute.For<IJwtTokenService>();

    private readonly LoginCommandHandler _handler;

    private readonly User _testUser;

    public LoginCommandHandlerTests()
    {
        var jwtSettings = Options.Create(new JwtSettings
        {
            SecretKey = "test-secret-key-that-is-long-enough-for-hmac",
            Issuer = "test-issuer",
            Audience = "test-audience",
            AccessTokenExpirationMinutes = 30,
            RefreshTokenExpirationDays = 7
        });
        var securitySettings = Options.Create(new SecuritySettings
        {
            MaxFailedLoginAttempts = 5,
            LockoutDurationMinutes = 15
        });

        _handler = new LoginCommandHandler(
            _userRepository, _failedLoginAttemptRepository, _refreshTokenRepository,
            _unitOfWork, _jwtTokenService, jwtSettings, securitySettings);

        _testUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Test User",
            Email = "test@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongP@ss1", 4),
            FailedLoginAttempts = 0
        };
    }

    [Fact]
    public async Task Handle_Given_ValidCredentials_Should_ReturnLoginResponse()
    {
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(0);
        _jwtTokenService.GenerateAccessToken(_testUser).Returns("access-token");
        _jwtTokenService.GenerateRefreshToken().Returns("refresh-token");

        var command = new LoginCommand { Email = "test@example.com", Password = "StrongP@ss1" };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.AccessToken.Should().Be("access-token");
        result.RefreshToken.Should().Be("refresh-token");
        result.User.Id.Should().Be(_testUser.Id);
        result.User.Email.Should().Be("test@example.com");
    }

    [Fact]
    public async Task Handle_Given_NonExistentUser_Should_ThrowUnauthorizedException()
    {
        _userRepository.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var command = new LoginCommand { Email = "unknown@example.com", Password = "anypass" };

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("Invalid email or password");
    }

    [Fact]
    public async Task Handle_Given_AccountLocked_Should_ThrowAccountLockedException()
    {
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(5);

        var command = new LoginCommand { Email = "test@example.com", Password = "StrongP@ss1" };

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<AccountLockedException>();
    }

    [Fact]
    public async Task Handle_Given_WrongPassword_Should_RecordFailedAttempt()
    {
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(0);

        var command = new LoginCommand { Email = "test@example.com", Password = "WrongP@ss1" };

        var act = () => _handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<UnauthorizedException>();

        await _failedLoginAttemptRepository.Received(1)
            .AddAttemptAsync(_testUser.Id, null, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_WrongPasswordTriggersLockout_Should_SetAccountLockedUntil()
    {
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(4); // 4 existing + 1 new = 5 = triggers lockout

        var command = new LoginCommand { Email = "test@example.com", Password = "WrongP@ss1" };

        var act = () => _handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<UnauthorizedException>();

        _testUser.AccountLockedUntil.Should().NotBeNull();
        _userRepository.Received(1).Update(_testUser);
    }

    [Fact]
    public async Task Handle_Given_SuccessfulLogin_Should_ResetFailedAttempts()
    {
        _testUser.FailedLoginAttempts = 3;
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(3);
        _jwtTokenService.GenerateAccessToken(_testUser).Returns("access-token");
        _jwtTokenService.GenerateRefreshToken().Returns("refresh-token");

        var command = new LoginCommand { Email = "test@example.com", Password = "StrongP@ss1" };
        await _handler.Handle(command, CancellationToken.None);

        _testUser.FailedLoginAttempts.Should().Be(0);
        _testUser.AccountLockedUntil.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Given_SuccessfulLogin_Should_SaveRefreshToken()
    {
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(0);
        _jwtTokenService.GenerateAccessToken(_testUser).Returns("access-token");
        _jwtTokenService.GenerateRefreshToken().Returns("refresh-token");

        var command = new LoginCommand { Email = "test@example.com", Password = "StrongP@ss1" };
        await _handler.Handle(command, CancellationToken.None);

        await _refreshTokenRepository.Received(1)
            .AddAsync(Arg.Is<RefreshToken>(rt =>
                rt.TokenValue == "refresh-token" &&
                rt.UserId == _testUser.Id &&
                !rt.IsRevoked), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_EmailWithWhitespaceAndCasing_Should_Normalize()
    {
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(0);
        _jwtTokenService.GenerateAccessToken(_testUser).Returns("access-token");
        _jwtTokenService.GenerateRefreshToken().Returns("refresh-token");

        var command = new LoginCommand { Email = "  TEST@Example.COM  ", Password = "StrongP@ss1" };
        await _handler.Handle(command, CancellationToken.None);

        await _userRepository.Received(1).FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_JwtServiceThrows_Should_ThrowApiException()
    {
        _userRepository.FindByEmailAsync("test@example.com", Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _failedLoginAttemptRepository.GetRecentAttemptsCountAsync(_testUser.Id, 15, Arg.Any<CancellationToken>())
            .Returns(0);
        _jwtTokenService.GenerateAccessToken(_testUser).Throws(new Exception("Service down"));

        var command = new LoginCommand { Email = "test@example.com", Password = "StrongP@ss1" };

        var act = () => _handler.Handle(command, CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(500);
    }
}
