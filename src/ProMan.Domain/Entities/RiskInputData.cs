using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class RiskInputData : BaseEntity
{
    public Guid ProjectId { get; set; }
    public ProjectType? ProjectType { get; set; }
    public ProjectSize ProjectSize { get; set; }
    public string? IndustryDomain { get; set; }
    public BudgetRange? BudgetRange { get; set; }
    public TimelineDuration? TimelineDuration { get; set; }
    public ResourceAvailability? ResourceAvailability { get; set; }
    public TeamExperienceLevel? TeamExperienceLevel { get; set; }
    public TechnologyComplexity? TechnologyComplexity { get; set; }
    public int? ExternalDependenciesCount { get; set; }
    public string? ExternalDependenciesDescription { get; set; }
    public string? AdditionalContext { get; set; }

    public Project Project { get; set; } = null!;
}
// Risk data analysis inputs
