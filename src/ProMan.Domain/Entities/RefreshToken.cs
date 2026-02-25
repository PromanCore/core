using ProMan.Domain.Common;

namespace ProMan.Domain.Entities;

public class RefreshToken : BaseEntity
{
    public string TokenValue { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime? RevokedAt { get; set; }

    public User User { get; set; } = null!;
}
