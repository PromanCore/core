namespace ProMan.Application.Common.Models.AI;

public class IndividualAnalysisResponseDto
{
    public IndividualSkillsAdequacyAssessmentDto SkillsAdequacyAssessment { get; set; } = new();
    public IndividualRoleFitEvaluationDto RoleFitEvaluation { get; set; } = new();
    public IndividualPerformancePotentialDto PerformancePotential { get; set; } = new();
    public List<IndividualDevelopmentRecommendationDto> DevelopmentRecommendations { get; set; } = [];
    public string? ConfidenceLevel { get; set; }
    public string? Summary { get; set; }
}

public class TeamAnalysisResponseDto
{
    public TeamCompositionBalanceDto TeamCompositionBalance { get; set; } = new();
    public TeamSkillCoverageAnalysisDto SkillCoverageAnalysis { get; set; } = new();
    public List<TeamCapabilityGapDto> CapabilityGaps { get; set; } = [];
    public List<string> TeamStrengths { get; set; } = [];
    public List<TeamOptimizationRecommendationDto> OptimizationRecommendations { get; set; } = [];
    public string? ConfidenceLevel { get; set; }
    public string? Summary { get; set; }
}

public class IndividualSkillsAdequacyAssessmentDto
{
    public int? OverallScore { get; set; }
    public string? Details { get; set; }
    public List<IndividualSkillBreakdownItemDto> SkillBreakdown { get; set; } = [];
}

public class IndividualSkillBreakdownItemDto
{
    public string? SkillName { get; set; }
    public string? Adequacy { get; set; }
    public string? Notes { get; set; }
}

public class IndividualRoleFitEvaluationDto
{
    public int? FitScore { get; set; }
    public string? FitLevel { get; set; }
    public string? Details { get; set; }
    public List<string> SuggestedRoles { get; set; } = [];
}

public class IndividualPerformancePotentialDto
{
    public string? PotentialLevel { get; set; }
    public string? Details { get; set; }
    public List<string> GrowthAreas { get; set; } = [];
}

public class IndividualDevelopmentRecommendationDto
{
    public string? Priority { get; set; }
    public string? Recommendation { get; set; }
    public string? ExpectedImpact { get; set; }
    public string? Timeframe { get; set; }
}

public class TeamCompositionBalanceDto
{
    public int? OverallScore { get; set; }
    public string? Details { get; set; }
    public string? RoleBalance { get; set; }
    public string? ExperienceBalance { get; set; }
}

public class TeamSkillCoverageAnalysisDto
{
    public int? CoverageScore { get; set; }
    public List<string> WellCoveredSkills { get; set; } = [];
    public List<string> Gaps { get; set; } = [];
    public List<string> Redundancies { get; set; } = [];
}

public class TeamCapabilityGapDto
{
    public string? GapName { get; set; }
    public string? Severity { get; set; }
    public string? Description { get; set; }
    public string? Recommendation { get; set; }
}

public class TeamOptimizationRecommendationDto
{
    public string? Priority { get; set; }
    public string? Recommendation { get; set; }
    public string? ExpectedImpact { get; set; }
}

public class RiskAnalysisResponseDto
{
    public List<IdentifiedRiskDto> IdentifiedRisks { get; set; } = [];
    public int? OverallRiskHealthScore { get; set; }
    public List<RiskPredictiveWarningDto> PredictiveWarnings { get; set; } = [];
    public RiskSummaryAndRecommendationsDto SummaryAndRecommendations { get; set; } = new();
}

public class IdentifiedRiskDto
{
    public string? RiskName { get; set; }
    public string? Description { get; set; }
    public string? Level { get; set; }
    public string? Category { get; set; }
    public string? Likelihood { get; set; }
    public string? Impact { get; set; }
    public string? MitigationRecommendation { get; set; }
}

public class RiskPredictiveWarningDto
{
    public string? Warning { get; set; }
    public string? Severity { get; set; }
    public string? Details { get; set; }
}

public class RiskSummaryAndRecommendationsDto
{
    public string? Summary { get; set; }
    public List<RiskActionableRecommendationDto> ActionableRecommendations { get; set; } = [];
}

public class RiskActionableRecommendationDto
{
    public string? Priority { get; set; }
    public string? Recommendation { get; set; }
    public string? ExpectedImpact { get; set; }
}

public class SuccessPredictionResponseDto
{
    public int? SuccessProbability { get; set; }
    public string? ConfidenceLevel { get; set; }
    public List<SuccessFactorDto> KeySuccessFactors { get; set; } = [];
    public List<SuccessFactorDto> KeyRiskFactors { get; set; } = [];
    public List<SuccessImprovementRecommendationDto> ImprovementRecommendations { get; set; } = [];
    public SuccessExpectedDeliveryConfidenceDto ExpectedDeliveryConfidence { get; set; } = new();
    public string? Summary { get; set; }
}

public class SuccessFactorDto
{
    public string? Factor { get; set; }
    public string? Impact { get; set; }
    public string? Details { get; set; }
}

public class SuccessImprovementRecommendationDto
{
    public string? Priority { get; set; }
    public string? Recommendation { get; set; }
    public string? ExpectedImpactOnSuccess { get; set; }
}

public class SuccessExpectedDeliveryConfidenceDto
{
    public string? OnTimeDelivery { get; set; }
    public string? OnBudget { get; set; }
    public string? QualityTargetsMet { get; set; }
}
