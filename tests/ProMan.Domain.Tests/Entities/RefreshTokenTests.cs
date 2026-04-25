using FluentAssertions;
using ProMan.Domain.Entities;

namespace ProMan.Domain.Tests.Entities;

public class RefreshTokenTests
{
    [Fact]
    public void NewRefreshToken_ShouldHaveDefaultValues()
    {
        var token = new RefreshToken();

        token.TokenValue.Should().BeEmpty();
        token.IsRevoked.Should().BeFalse();
        token.RevokedAt.Should().BeNull();
    }

    [Fact]
    public void RefreshToken_ShouldTrackRevocation()
    {
        var revokedAt = DateTime.UtcNow;
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenValue = "test-token",
            UserId = Guid.NewGuid(),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = true,
            RevokedAt = revokedAt
        };

        token.IsRevoked.Should().BeTrue();
        token.RevokedAt.Should().Be(revokedAt);
    }
}
