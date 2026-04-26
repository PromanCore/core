using FluentAssertions;
using NSubstitute;
using ProMan.Application.Features.Auth.Commands.Logout;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Auth.Handlers;

public class LogoutCommandHandlerTests
{
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly LogoutCommandHandler _handler;

    public LogoutCommandHandlerTests()
    {
        _handler = new LogoutCommandHandler(_refreshTokenRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_Given_ValidActiveToken_Should_RevokeIt()
    {
        var token = new RefreshToken
        {
            TokenValue = "active-token",
            IsRevoked = false,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _refreshTokenRepository.FindByTokenValueAsync("active-token", Arg.Any<CancellationToken>())
            .Returns(token);

        var command = new LogoutCommand { RefreshToken = "active-token" };
        await _handler.Handle(command, CancellationToken.None);

        token.IsRevoked.Should().BeTrue();
        token.RevokedAt.Should().NotBeNull();
        _refreshTokenRepository.Received(1).Update(token);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_AlreadyRevokedToken_Should_NotUpdateOrSave()
    {
        var token = new RefreshToken
        {
            TokenValue = "revoked-token",
            IsRevoked = true,
            RevokedAt = DateTime.UtcNow.AddHours(-1)
        };
        _refreshTokenRepository.FindByTokenValueAsync("revoked-token", Arg.Any<CancellationToken>())
            .Returns(token);

        var command = new LogoutCommand { RefreshToken = "revoked-token" };
        await _handler.Handle(command, CancellationToken.None);

        _refreshTokenRepository.DidNotReceive().Update(Arg.Any<RefreshToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Given_NonExistentToken_Should_CompleteWithoutError()
    {
        _refreshTokenRepository.FindByTokenValueAsync("unknown-token", Arg.Any<CancellationToken>())
            .Returns((RefreshToken?)null);

        var command = new LogoutCommand { RefreshToken = "unknown-token" };

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().NotThrowAsync();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
