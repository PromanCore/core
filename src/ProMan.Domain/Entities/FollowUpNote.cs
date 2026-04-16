using ProMan.Domain.Common;

namespace ProMan.Domain.Entities;

public class FollowUpNote : BaseEntity
{
    public Guid MemberId { get; set; }
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;

    public TeamMember Member { get; set; } = null!;
}
