using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.Commands.RefreshToken;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class RefreshTokenCommandHandlerTests
{
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IJwtTokenService _jwtTokenService = Substitute.For<IJwtTokenService>();
    private readonly RefreshTokenCommandHandler _handler;
    private readonly User _testUser;

    public RefreshTokenCommandHandlerTests()
    {
        var jwtSettings = Options.Create(new JwtSettings
        {
            AccessTokenExpirationMinutes = 30,
            RefreshTokenExpirationDays = 7
        });

        _handler = new RefreshTokenCommandHandler(
            _refreshTokenRepository, _userRepository, _unitOfWork, _jwtTokenService, jwtSettings);

        _testUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Test User",
            Email = "test@example.com"
        };
    }

    [Fact]
    public async Task Handle_Given_ValidToken_Should_ReturnNewTokens()
    {
        var existingToken = new Domain.Entities.RefreshToken
        {
            TokenValue = "old-token",
            UserId = _testUser.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };
        _refreshTokenRepository.FindByTokenValueAsync("old-token", Arg.Any<CancellationToken>())
            .Returns(existingToken);
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _jwtTokenService.GenerateAccessToken(_testUser).Returns("new-access-token");
        _jwtTokenService.GenerateRefreshToken().Returns("new-refresh-token");

        var command = new RefreshTokenCommand { RefreshToken = "old-token" };
        var result = await _handler.Handle(command, CancellationToken.None);

        result.AccessToken.Should().Be("new-access-token");
        result.RefreshToken.Should().Be("new-refresh-token");
    }

    [Fact]
    public async Task Handle_Given_ValidToken_Should_RevokeOldToken()
    {
        var existingToken = new Domain.Entities.RefreshToken
        {
            TokenValue = "old-token",
            UserId = _testUser.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };
        _refreshTokenRepository.FindByTokenValueAsync("old-token", Arg.Any<CancellationToken>())
            .Returns(existingToken);
        _userRepository.GetByIdAsync(_testUser.Id, Arg.Any<CancellationToken>())
            .Returns(_testUser);
        _jwtTokenService.GenerateAccessToken(_testUser).Returns("at");
        _jwtTokenService.GenerateRefreshToken().Returns("rt");

        var command = new RefreshTokenCommand { RefreshToken = "old-token" };
        await _handler.Handle(command, CancellationToken.None);

        existingToken.IsRevoked.Should().BeTrue();
        existingToken.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_Given_NonExistentToken_Should_ThrowUnauthorizedException()
    {
        _refreshTokenRepository.FindByTokenValueAsync("invalid", Arg.Any<CancellationToken>())
            .Returns((Domain.Entities.RefreshToken?)null);

        var command = new RefreshTokenCommand { RefreshToken = "invalid" };
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("Invalid refresh token");
    }

    [Fact]
    public async Task Handle_Given_RevokedToken_Should_ThrowUnauthorizedException()
    {
        var revokedToken = new Domain.Entities.RefreshToken
        {
            TokenValue = "revoked-token",
            UserId = _testUser.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = true
        };
        _refreshTokenRepository.FindByTokenValueAsync("revoked-token", Arg.Any<CancellationToken>())
            .Returns(revokedToken);

        var command = new RefreshTokenCommand { RefreshToken = "revoked-token" };
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("*invalidated*");
    }

    [Fact]
    public async Task Handle_Given_ExpiredToken_Should_ThrowUnauthorizedException()
    {
        var expiredToken = new Domain.Entities.RefreshToken
        {
            TokenValue = "expired-token",
            UserId = _testUser.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(-1),
            IsRevoked = false
        };
        _refreshTokenRepository.FindByTokenValueAsync("expired-token", Arg.Any<CancellationToken>())
            .Returns(expiredToken);

        var command = new RefreshTokenCommand { RefreshToken = "expired-token" };
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("*expired*");
    }

    [Fact]
    public async Task Handle_Given_UserNotFound_Should_ThrowUnauthorizedException()
    {
        var token = new Domain.Entities.RefreshToken
        {
            TokenValue = "valid-token",
            UserId = Guid.NewGuid(),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };
        _refreshTokenRepository.FindByTokenValueAsync("valid-token", Arg.Any<CancellationToken>())
            .Returns(token);
        _userRepository.GetByIdAsync(token.UserId, Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var command = new RefreshTokenCommand { RefreshToken = "valid-token" };
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }
}
