using System.Text.Json;
using ProMan.Domain.Enums;

namespace ProMan.Application.Common.Models.AI;

public static class AIResponseSchemas
{
    public static string GetSchemaInstruction(AnalysisType analysisType)
    {
        var schema = analysisType switch
        {
            AnalysisType.Individual => CreateIndividualSchema(),
            AnalysisType.Team => CreateTeamSchema(),
            AnalysisType.Risk => CreateRiskSchema(),
            AnalysisType.Success => CreateSuccessSchema(),
            _ => throw new ArgumentOutOfRangeException(nameof(analysisType), analysisType, "Unsupported analysis type.")
        };

        return JsonSerializer.Serialize(schema, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }

    private static object CreateIndividualSchema() => new
    {
        skillsAdequacyAssessment = new
        {
            overallScore = "number (0-100)",
            details = "string",
            skillBreakdown = new[]
            {
                new
                {
                    skillName = "string",
                    adequacy = "string",
                    notes = "string"
                }
            }
        },
        roleFitEvaluation = new
        {
            fitScore = "number (0-100)",
            fitLevel = "PoorFit|PartialFit|GoodFit|ExcellentFit",
            details = "string",
            suggestedRoles = new[] { "string" }
        },
        performancePotential = new
        {
            potentialLevel = "Low|Moderate|High|Exceptional",
            details = "string",
            growthAreas = new[] { "string" }
        },
        developmentRecommendations = new[]
        {
            new
            {
                priority = "High|Medium|Low",
                recommendation = "string",
                expectedImpact = "string",
                timeframe = "string"
            }
        },
        confidenceLevel = "low|medium|high"
        ,
        summary = "string"
    };

    private static object CreateTeamSchema() => new
    {
        teamCompositionBalance = new
        {
            overallScore = "number (0-100)",
            details = "string",
            roleBalance = "string",
            experienceBalance = "string"
        },
        skillCoverageAnalysis = new
        {
            coverageScore = "number (0-100)",
            wellCoveredSkills = new[] { "string" },
            gaps = new[] { "string" },
            redundancies = new[] { "string" }
        },
        capabilityGaps = new[]
        {
            new
            {
                gapName = "string",
                severity = "string",
                description = "string",
                recommendation = "string"
            }
        },
        teamStrengths = new[] { "string" },
        optimizationRecommendations = new[]
        {
            new
            {
                priority = "High|Medium|Low",
                recommendation = "string",
                expectedImpact = "string"
            }
        },
        confidenceLevel = "low|medium|high"
        ,
        summary = "string"
    };

    private static object CreateRiskSchema() => new
    {
        identifiedRisks = new[]
        {
            new
            {
                riskName = "string",
                description = "string",
                level = "Low|Medium|High|Critical",
                category = "string",
                likelihood = "Low|Medium|High",
                impact = "Low|Medium|High",
                mitigationRecommendation = "string"
            }
        },
        overallRiskHealthScore = "number (0-100)",
        predictiveWarnings = new[]
        {
            new
            {
                warning = "string",
                severity = "Info|Warning|Critical",
                details = "string"
            }
        },
        summaryAndRecommendations = new
        {
            summary = "string",
            actionableRecommendations = new[]
            {
                new
                {
                    priority = "High|Medium|Low",
                    recommendation = "string",
                    expectedImpact = "string"
                }
            }
        }
    };

    private static object CreateSuccessSchema() => new
    {
        successProbability = "number (0-100)",
        confidenceLevel = "Low|Medium|High",
        keySuccessFactors = new[]
        {
            new
            {
                factor = "string",
                impact = "Low|Medium|High",
                details = "string"
            }
        },
        keyRiskFactors = new[]
        {
            new
            {
                factor = "string",
                impact = "Low|Medium|High",
                details = "string"
            }
        },
        improvementRecommendations = new[]
        {
            new
            {
                priority = "High|Medium|Low",
                recommendation = "string",
                expectedImpactOnSuccess = "string"
            }
        },
        expectedDeliveryConfidence = new
        {
            onTimeDelivery = "Low|Medium|High",
            onBudget = "Low|Medium|High",
            qualityTargetsMet = "Low|Medium|High"
        },
        summary = "string"
    };
}
