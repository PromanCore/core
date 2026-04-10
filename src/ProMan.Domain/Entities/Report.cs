using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class Report : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid? MemberId { get; set; }
    public ReportType ReportType { get; set; }
    public string ReportContent { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }

    public Project Project { get; set; } = null!;
    public TeamMember? Member { get; set; }
}
