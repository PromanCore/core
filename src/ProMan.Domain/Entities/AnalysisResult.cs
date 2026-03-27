using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class AnalysisResult : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid? MemberId { get; set; }
    public AnalysisType AnalysisType { get; set; }
    public AnalysisStatus Status { get; set; }
    public int Version { get; set; }
    public string ResultData { get; set; } = string.Empty;
    public bool PartialResponse { get; set; }
    public string? DataSourcesUsed { get; set; }

    public Project Project { get; set; } = null!;
    public TeamMember? Member { get; set; }
}
