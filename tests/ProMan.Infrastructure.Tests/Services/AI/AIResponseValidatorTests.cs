using FluentAssertions;
using ProMan.Application.Common.Models.AI;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Services.AI;

namespace ProMan.Infrastructure.Tests.Services.AI;

public class AIResponseValidatorTests
{
    private readonly AIResponseValidator _validator = new();

    [Fact]
    public void ValidateAndParse_GivenValidIndividualResponse_ShouldReturnTypedResult()
    {
        const string rawResponse = """
                                   {
                                     "skillsAdequacyAssessment": {
                                       "overallScore": 91,
                                       "details": "Strong backend profile",
                                       "skillBreakdown": [
                                         {
                                           "skillName": "Java",
                                           "adequacy": "Expert",
                                           "notes": "Great fit"
                                         }
                                       ]
                                     },
                                     "roleFitEvaluation": {
                                       "fitScore": 88,
                                       "fitLevel": "ExcellentFit",
                                       "details": "Excellent alignment",
                                       "suggestedRoles": ["Backend Lead"]
                                     },
                                     "performancePotential": {
                                       "potentialLevel": "High",
                                       "details": "Strong upside",
                                       "growthAreas": ["Cloud architecture"]
                                     },
                                     "developmentRecommendations": [
                                       {
                                         "priority": "High",
                                         "recommendation": "Deepen Kubernetes knowledge",
                                         "expectedImpact": "Improve deployment independence",
                                         "timeframe": "2 months"
                                       }
                                     ],
                                     "summary": "Strong contributor",
                                     "confidenceLevel": "high"
                                   }
                                   """;

        var result = _validator.ValidateAndParse<IndividualAnalysisResponseDto>(rawResponse, AnalysisType.Individual);

        result.IsValid.Should().BeTrue();
        result.IsPartialResponse.Should().BeFalse();
        result.ParsedResult!.SkillsAdequacyAssessment.OverallScore.Should().Be(91);
        result.ValidFieldCount.Should().Be(5);
    }

    [Fact]
    public void ValidateAndParse_GivenEightyPercentValidFields_ShouldAcceptPartialResponse()
    {
        const string rawResponse = """
                                   {
                                     "skillsAdequacyAssessment": {
                                       "overallScore": 78,
                                       "details": "Solid profile",
                                       "skillBreakdown": [
                                         {
                                           "skillName": "Java",
                                           "adequacy": "Strong",
                                           "notes": "Good fit"
                                         }
                                       ]
                                     },
                                     "roleFitEvaluation": {
                                       "fitScore": 80,
                                       "fitLevel": "GoodFit",
                                       "details": "Good alignment",
                                       "suggestedRoles": ["Backend Engineer"]
                                     },
                                     "performancePotential": {
                                       "potentialLevel": "Moderate",
                                       "details": "Healthy growth path",
                                       "growthAreas": ["Communication"]
                                     },
                                     "developmentRecommendations": [
                                       {
                                         "priority": "Medium",
                                         "recommendation": "Improve prioritization",
                                         "expectedImpact": "Better sprint planning",
                                         "timeframe": "1 month"
                                       }
                                     ],
                                     "summary": "Solid profile",
                                     "confidenceLevel": "invalid"
                                   }
                                   """;

        var result = _validator.ValidateAndParse<IndividualAnalysisResponseDto>(rawResponse, AnalysisType.Individual);

        result.IsValid.Should().BeTrue();
        result.IsPartialResponse.Should().BeFalse();
        result.ValidFieldCount.Should().Be(5);
        result.TotalExpectedFields.Should().Be(5);
    }

    [Fact]
    public void ValidateAndParse_GivenLessThanEightyPercentValidFields_ShouldRejectResponse()
    {
        const string rawResponse = """
                                   {
                                     "skillsAdequacyAssessment": {
                                       "overallScore": 70
                                     },
                                     "roleFitEvaluation": {
                                       "fitScore": 75,
                                       "fitLevel": "WrongFit"
                                     },
                                     "summary": "Incomplete"
                                   }
                                   """;

        var result = _validator.ValidateAndParse<IndividualAnalysisResponseDto>(rawResponse, AnalysisType.Individual);

        result.IsValid.Should().BeFalse();
        result.ValidFieldCount.Should().Be(1);
        result.TotalExpectedFields.Should().Be(5);
    }

    [Fact]
    public void ValidateAndParse_ShouldSanitizeHtmlAndTruncateLargeResponses()
    {
        var rawResponse = $$"""
                            {
                              "skillsAdequacyAssessment": {
                                "overallScore": 88,
                                "details": "<b>Ready</b> & go {{new string('x', 51000)}}",
                                "skillBreakdown": [
                                  {
                                    "skillName": "Leadership",
                                    "adequacy": "Strong",
                                    "notes": "<script>alert(1)</script>Ownership"
                                  }
                                ]
                              },
                              "roleFitEvaluation": {
                                "fitScore": 85,
                                "fitLevel": "GoodFit",
                                "details": "Good fit",
                                "suggestedRoles": ["Lead"]
                              },
                              "performancePotential": {
                                "potentialLevel": "High",
                                "details": "Strong future",
                                "growthAreas": ["Communication"]
                              },
                              "developmentRecommendations": [
                                {
                                  "priority": "Low",
                                  "recommendation": "Keep improving",
                                  "expectedImpact": "Steady growth",
                                  "timeframe": "Ongoing"
                                }
                              ],
                              "summary": "Concise summary"
                            }
                            """;

        var result = _validator.ValidateAndParse<IndividualAnalysisResponseDto>(rawResponse, AnalysisType.Individual);

        result.IsValid.Should().BeTrue();
        result.ParsedResult!.SkillsAdequacyAssessment.Details.Should().Contain("Ready");
        result.ParsedResult.SkillsAdequacyAssessment.Details.Should().Contain("&amp;");
        result.ParsedResult.SkillsAdequacyAssessment.Details.Should().NotContain("<b>");
        result.ParsedResult.SkillsAdequacyAssessment.SkillBreakdown.Single().Notes.Should().NotContain("<script>");
        result.ParsedResult.SkillsAdequacyAssessment.Details!.Length.Should().BeLessThan(51020);
    }

    [Fact]
    public void ValidateAndParse_GivenValidRiskResponse_ShouldReturnTypedResult()
    {
        const string rawResponse = """
                                   {
                                     "identifiedRisks": [
                                       {
                                         "riskName": "Migration complexity",
                                         "description": "Complex technical migration",
                                         "level": "Critical",
                                         "category": "Technical",
                                         "likelihood": "High",
                                         "impact": "High",
                                         "mitigationRecommendation": "Use phased rollout"
                                       }
                                     ],
                                     "overallRiskHealthScore": 42,
                                     "predictiveWarnings": [
                                       {
                                         "warning": "Timeline pressure likely to increase",
                                         "severity": "Warning",
                                         "details": "Large scope and complexity increase schedule risk."
                                       }
                                     ],
                                     "summaryAndRecommendations": {
                                       "summary": "The project carries elevated delivery risk.",
                                       "actionableRecommendations": [
                                         {
                                           "priority": "High",
                                           "recommendation": "Add mitigation checkpoints",
                                           "expectedImpact": "Improves delivery predictability"
                                         }
                                       ]
                                     }
                                   }
                                   """;

        var result = _validator.ValidateAndParse<RiskAnalysisResponseDto>(rawResponse, AnalysisType.Risk);

        result.IsValid.Should().BeTrue();
        result.IsPartialResponse.Should().BeFalse();
        result.ParsedResult!.OverallRiskHealthScore.Should().Be(42);
        result.ValidFieldCount.Should().Be(5);
    }

    [Fact]
    public void ValidateAndParse_GivenEightyPercentValidRiskFields_ShouldAcceptPartialResponse()
    {
        const string rawResponse = """
                                   {
                                     "identifiedRisks": [
                                       {
                                         "riskName": "Migration complexity",
                                         "description": "Complex technical migration",
                                         "level": "Critical",
                                         "category": "Technical",
                                         "likelihood": "High",
                                         "impact": "High",
                                         "mitigationRecommendation": "Use phased rollout"
                                       }
                                     ],
                                     "overallRiskHealthScore": 42,
                                     "predictiveWarnings": [
                                       {
                                         "warning": "Timeline pressure likely to increase",
                                         "severity": "Warning",
                                         "details": "Large scope and complexity increase schedule risk."
                                       }
                                     ],
                                     "summaryAndRecommendations": {
                                       "summary": "The project carries elevated delivery risk.",
                                       "actionableRecommendations": []
                                     }
                                   }
                                   """;

        var result = _validator.ValidateAndParse<RiskAnalysisResponseDto>(rawResponse, AnalysisType.Risk);

        result.IsValid.Should().BeTrue();
        result.IsPartialResponse.Should().BeTrue();
        result.ValidFieldCount.Should().Be(4);
        result.TotalExpectedFields.Should().Be(5);
    }

    [Fact]
    public void ValidateAndParse_GivenValidSuccessPredictionResponse_ShouldReturnTypedResult()
    {
        const string rawResponse = """
                                   {
                                     "successProbability": 72,
                                     "confidenceLevel": "Medium",
                                     "keySuccessFactors": [
                                       {
                                         "factor": "Strong stakeholder alignment",
                                         "impact": "High",
                                         "details": "Stakeholders are consistently engaged."
                                       }
                                     ],
                                     "keyRiskFactors": [
                                       {
                                         "factor": "Requirements volatility",
                                         "impact": "High",
                                         "details": "Requirements stability remains moderate."
                                       }
                                     ],
                                     "improvementRecommendations": [
                                       {
                                         "priority": "High",
                                         "recommendation": "Stabilize requirements early",
                                         "expectedImpactOnSuccess": "Improves delivery predictability"
                                       }
                                     ],
                                     "expectedDeliveryConfidence": {
                                       "onTimeDelivery": "Medium",
                                       "onBudget": "Medium",
                                       "qualityTargetsMet": "High"
                                     },
                                     "summary": "The project has a moderate-to-strong likelihood of success."
                                   }
                                   """;

        var result = _validator.ValidateAndParse<SuccessPredictionResponseDto>(rawResponse, AnalysisType.Success);

        result.IsValid.Should().BeTrue();
        result.IsPartialResponse.Should().BeFalse();
        result.ParsedResult!.SuccessProbability.Should().Be(72);
        result.ValidFieldCount.Should().Be(7);
        result.TotalExpectedFields.Should().Be(7);
    }
}
