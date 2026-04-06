using ProMan.Application.Common.Models.AI;
using ProMan.Domain.Entities;
using ProMan.Application.Features.Projects;

namespace ProMan.Application.Features.TeamAnalysis.DTOs;

public class IndividualAnalysisResponse
{
    public Guid AnalysisId { get; set; }
    public string AnalysisType { get; set; } = string.Empty;
    public Guid MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public IndividualSkillsAdequacyAssessmentDto SkillsAdequacyAssessment { get; set; } = new();
    public IndividualRoleFitEvaluationDto RoleFitEvaluation { get; set; } = new();
    public IndividualPerformancePotentialDto PerformancePotential { get; set; } = new();
    public IReadOnlyList<IndividualDevelopmentRecommendationDto> DevelopmentRecommendations { get; set; } = [];
    public string? Summary { get; set; }
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
    public bool PartialResponse { get; set; }
}

public class TeamAnalysisResponse
{
    public Guid AnalysisId { get; set; }
    public string AnalysisType { get; set; } = string.Empty;
    public TeamCompositionBalanceDto TeamCompositionBalance { get; set; } = new();
    public TeamSkillCoverageAnalysisDto SkillCoverageAnalysis { get; set; } = new();
    public IReadOnlyList<TeamCapabilityGapDto> CapabilityGaps { get; set; } = [];
    public IReadOnlyList<string> TeamStrengths { get; set; } = [];
    public IReadOnlyList<TeamOptimizationRecommendationDto> OptimizationRecommendations { get; set; } = [];
    public string? Summary { get; set; }
    public DateTime Timestamp { get; set; }
    public int Version { get; set; }
    public bool PartialResponse { get; set; }
}

internal static class TeamAnalysisResponseMapper
{
    public static IndividualAnalysisResponse ToContractResponse(
        this AnalysisResult analysis,
        Guid memberId,
        string memberName,
        IndividualAnalysisResponseDto payload)
    {
        return new IndividualAnalysisResponse
        {
            AnalysisId = analysis.Id,
            AnalysisType = TeamAnalysisContractMapper.ToContractValue(analysis.AnalysisType),
            MemberId = memberId,
            MemberName = memberName,
            SkillsAdequacyAssessment = payload.SkillsAdequacyAssessment,
            RoleFitEvaluation = payload.RoleFitEvaluation,
            PerformancePotential = payload.PerformancePotential,
            DevelopmentRecommendations = payload.DevelopmentRecommendations,
            Summary = payload.Summary,
            Timestamp = analysis.UpdatedAt,
            Version = analysis.Version,
            PartialResponse = analysis.PartialResponse
        };
    }

    public static TeamAnalysisResponse ToContractResponse(
        this AnalysisResult analysis,
        TeamAnalysisResponseDto payload)
    {
        return new TeamAnalysisResponse
        {
            AnalysisId = analysis.Id,
            AnalysisType = TeamAnalysisContractMapper.ToContractValue(analysis.AnalysisType),
            TeamCompositionBalance = payload.TeamCompositionBalance,
            SkillCoverageAnalysis = payload.SkillCoverageAnalysis,
            CapabilityGaps = payload.CapabilityGaps,
            TeamStrengths = payload.TeamStrengths,
            OptimizationRecommendations = payload.OptimizationRecommendations,
            Summary = payload.Summary,
            Timestamp = analysis.UpdatedAt,
            Version = analysis.Version,
            PartialResponse = analysis.PartialResponse
        };
    }

    public static AnalysisHistoryItemDto ToHistoryItem(this AnalysisResult analysis)
    {
        return new AnalysisHistoryItemDto
        {
            AnalysisId = analysis.Id,
            AnalysisType = TeamAnalysisContractMapper.ToContractValue(analysis.AnalysisType),
            MemberName = analysis.AnalysisType == ProMan.Domain.Enums.AnalysisType.Individual
                ? analysis.Member?.Name ?? "Deleted Member"
                : null,
            MemberId = analysis.MemberId,
            Status = ProjectContractMapper.ToContractValue(analysis.Status),
            Timestamp = analysis.CreatedAt,
            Version = analysis.Version
        };
    }
}
