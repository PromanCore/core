using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class ActivityLog : BaseEntity
{
    public Guid ProjectId { get; set; }
    public ActivityType ActivityType { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Metadata { get; set; }
    public Guid PerformedBy { get; set; }
    public DateTime Timestamp { get; set; }

    public Project Project { get; set; } = null!;
    public User PerformedByUser { get; set; } = null!;
}
