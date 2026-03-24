using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class SuccessInputData : BaseEntity
{
    public Guid ProjectId { get; set; }
    public int ProjectGoalsClarity { get; set; }
    public int RequirementsStability { get; set; }
    public StakeholderInvolvement? StakeholderInvolvement { get; set; }
    public int? TeamCapabilityAlignment { get; set; }
    public int? ToolTechnologyReadiness { get; set; }
    public RiskMitigationPlanning? RiskMitigationPlanning { get; set; }
    public HistoricalPerformance? HistoricalPerformance { get; set; }
    public int? QualityBenchmarks { get; set; }
    public string? AdditionalContext { get; set; }

    public Project Project { get; set; } = null!;
    public ICollection<ExpectedKPI> ExpectedKPIs { get; set; } = new List<ExpectedKPI>();
}
// Success data prediction inputs
