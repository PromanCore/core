using ProMan.Domain.Common;

namespace ProMan.Domain.Entities;

public class FailedLoginAttempt : BaseEntity
{
    public Guid UserId { get; set; }
    public DateTime AttemptedAt { get; set; }
    public string? IpAddress { get; set; }

    public User User { get; set; } = null!;
}
