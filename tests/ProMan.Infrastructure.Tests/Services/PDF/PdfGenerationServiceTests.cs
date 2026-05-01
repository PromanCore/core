using System.Text.Json;
using FluentAssertions;
using ProMan.Application.Common.Models.Reports;
using ProMan.Infrastructure.Services.PDF;
using UglyToad.PdfPig;

namespace ProMan.Infrastructure.Tests.Services.PDF;

public class PdfGenerationServiceTests
{
    private static readonly DateTime GeneratedAt = new(2025, 1, 25, 10, 30, 0, DateTimeKind.Utc);
    private readonly PdfGenerationService _service = new();

    [Theory]
    [InlineData("Individual Member", "Alex Chen")]
    [InlineData("Team Optimization", "DevOps Capability Gap")]
    [InlineData("Risk Analysis", "DevOps Capability Gap")]
    [InlineData("Success Prediction", "Strong stakeholder engagement")]
    public async Task GeneratePdfAsync_ShouldRenderCoreSections_ForSupportedReportTypes(string reportType, string expectedMarker)
    {
        var report = CreateReport(reportType);

        var pdfBytes = await _service.GeneratePdfAsync(report);

        pdfBytes.Should().NotBeEmpty();
        pdfBytes.Take(4).Should().Equal("%PDF"u8.ToArray());

        using var document = PdfDocument.Open(new MemoryStream(pdfBytes));
        var text = string.Join("\n", document.GetPages().Select(page => page.Text));

        text.Should().Contain("ProMan");
        text.Should().Contain("E-Commerce Platform Redesign");
        text.Should().Contain(reportType);
        text.Should().Contain("INPUT DATA SUMMARY");
        text.Should().Contain("ANALYSIS RESULTS");
        text.Should().Contain("RECOMMENDATIONS");
        text.Should().Contain("HIGH PRIORITY");
        text.Should().Contain("/100");
        text.Should().Contain(expectedMarker);
    }

    [Fact]
    public async Task GeneratePdfAsync_ForFullProjectSummary_ShouldIncludeTableOfContents_AndModuleSections()
    {
        var report = CreateReport("Full Project Summary");

        var pdfBytes = await _service.GeneratePdfAsync(report);

        pdfBytes.Should().NotBeEmpty();

        using var document = PdfDocument.Open(new MemoryStream(pdfBytes));
        var pages = document.GetPages().ToArray();
        var text = string.Join("\n", pages.Select(page => page.Text));

        pages.Length.Should().BeGreaterThan(1);
        text.Should().Contain("TABLE OF CONTENTS");
        text.Should().Contain("TEAM OPTIMIZATION");
        text.Should().Contain("RISK ANALYSIS");
        text.Should().Contain("SUCCESS PREDICTION");
        text.Should().Contain("CROSS-MODULE INSIGHTS");
        text.Should().Contain("RECOMMENDATIONS");
    }

    private static ReportContentDto CreateReport(string reportType)
    {
        return reportType switch
        {
            "Individual Member" => new ReportContentDto
            {
                ReportType = reportType,
                MemberId = Guid.NewGuid(),
                MemberName = "Alex Chen",
                Header = CreateHeader(reportType),
                InputSummary = ReportJsonHelper.ToElement(new
                {
                    name = "Alex Chen",
                    role = "Backend Developer",
                    experienceLevel = "Senior",
                    skills = new[]
                    {
                        new { skillName = "Java", proficiencyLevel = "Expert" },
                        new { skillName = "Docker", proficiencyLevel = "Advanced" }
                    }
                }),
                AnalysisResults = ReportJsonHelper.ToElement(new
                {
                    skillsAdequacy = new
                    {
                        overallScore = 85,
                        details = "Strong backend fundamentals"
                    },
                    roleFit = new
                    {
                        fitScore = 90,
                        fitLevel = "ExcellentFit"
                    },
                    performancePotential = new
                    {
                        potentialLevel = "High"
                    }
                }),
                Recommendations = CreateRecommendations(),
                Metadata = ReportJsonHelper.ToElement(new
                {
                    analysisVersion = 2,
                    analysisTimestamp = GeneratedAt,
                    partialResponse = false
                }),
                GeneratedAt = GeneratedAt
            },
            "Team Optimization" => new ReportContentDto
            {
                ReportType = reportType,
                Header = CreateHeader(reportType),
                InputSummary = ReportJsonHelper.ToElement(new
                {
                    teamSize = 4,
                    roleDistribution = new[]
                    {
                        new { role = "Backend Developer", count = 2 },
                        new { role = "Frontend Developer", count = 1 },
                        new { role = "QA Engineer", count = 1 }
                    }
                }),
                AnalysisResults = ReportJsonHelper.ToElement(new
                {
                    compositionBalance = new
                    {
                        overallScore = 72
                    },
                    skillCoverage = new
                    {
                        coverageScore = 68
                    },
                    capabilityGaps = new[]
                    {
                        new
                        {
                            gapName = "DevOps Capability Gap",
                            severity = "High",
                            recommendation = "Cross-train the team on DevOps practices"
                        }
                    },
                    teamStrengths = new[] { "Strong application engineering base" }
                }),
                Recommendations = CreateRecommendations(),
                Metadata = ReportJsonHelper.ToElement(new
                {
                    analysisVersion = 1,
                    analysisTimestamp = GeneratedAt,
                    partialResponse = false
                }),
                GeneratedAt = GeneratedAt
            },
            "Risk Analysis" => new ReportContentDto
            {
                ReportType = reportType,
                Header = CreateHeader(reportType),
                InputSummary = ReportJsonHelper.ToElement(new
                {
                    projectSize = "Large",
                    budgetRange = "500K-1M"
                }),
                AnalysisResults = ReportJsonHelper.ToElement(new
                {
                    overallRiskHealthScore = 42,
                    totalRisksIdentified = 2,
                    identifiedRisks = new[]
                    {
                        new
                        {
                            riskName = "Legacy System Migration Complexity",
                            level = "Critical",
                            category = "Technical"
                        },
                        new
                        {
                            riskName = "DevOps Capability Gap",
                            level = "High",
                            category = "Resource"
                        }
                    }
                }),
                Recommendations = CreateRecommendations(),
                Metadata = ReportJsonHelper.ToElement(new
                {
                    analysisVersion = 3,
                    analysisTimestamp = GeneratedAt,
                    dataSourcesUsed = new
                    {
                        teamDataIncluded = true
                    },
                    partialResponse = false
                }),
                GeneratedAt = GeneratedAt
            },
            "Success Prediction" => new ReportContentDto
            {
                ReportType = reportType,
                Header = CreateHeader(reportType),
                InputSummary = ReportJsonHelper.ToElement(new
                {
                    projectGoalsClarity = 8,
                    requirementsStability = 7,
                    expectedKPIs = new[]
                    {
                        new
                        {
                            kpiName = "Release readiness",
                            targetValue = "95",
                            unit = "%"
                        }
                    }
                }),
                AnalysisResults = ReportJsonHelper.ToElement(new
                {
                    successProbability = 72,
                    confidenceLevel = "High",
                    keySuccessFactors = new[]
                    {
                        new
                        {
                            factor = "Strong stakeholder engagement",
                            impact = "High"
                        }
                    },
                    expectedDeliveryConfidence = new
                    {
                        onTimeDelivery = "Medium",
                        qualityTargetsMet = "High"
                    }
                }),
                Recommendations = CreateRecommendations(),
                Metadata = ReportJsonHelper.ToElement(new
                {
                    analysisVersion = 4,
                    analysisTimestamp = GeneratedAt,
                    dataSourcesUsed = new
                    {
                        teamData = true,
                        riskData = true
                    },
                    partialResponse = false
                }),
                GeneratedAt = GeneratedAt
            },
            "Full Project Summary" => new ReportContentDto
            {
                ReportType = reportType,
                Header = CreateHeader(reportType),
                InputSummary = ReportJsonHelper.ToElement(new
                {
                    project = new
                    {
                        name = "E-Commerce Platform Redesign",
                        projectType = "Web",
                        industryDomain = "Retail"
                    },
                    modulesAvailable = new[] { "Team Optimization", "Risk Analysis", "Success Prediction" }
                }),
                AnalysisResults = ReportJsonHelper.ToElement(new
                {
                    teamOptimization = new
                    {
                        compositionBalance = new
                        {
                            overallScore = 72
                        },
                        capabilityGaps = new[]
                        {
                            new
                            {
                                gapName = "DevOps Capability Gap",
                                severity = "High"
                            }
                        }
                    },
                    riskAnalysis = new
                    {
                        overallRiskHealthScore = 42,
                        identifiedRisks = new[]
                        {
                            new
                            {
                                riskName = "Legacy System Migration Complexity",
                                level = "Critical"
                            }
                        }
                    },
                    successPrediction = new
                    {
                        successProbability = 72,
                        confidenceLevel = "High"
                    },
                    crossModuleInsights = new
                    {
                        keyThemes = new[] { "Delivery confidence depends on closing the DevOps gap." }
                    }
                }),
                Recommendations = CreateRecommendations(),
                Metadata = ReportJsonHelper.ToElement(new
                {
                    latestAnalysisVersions = new
                    {
                        teamOptimization = 1,
                        riskAnalysis = 3,
                        successPrediction = 4
                    },
                    partialResponse = false
                }),
                GeneratedAt = GeneratedAt
            },
            _ => throw new ArgumentOutOfRangeException(nameof(reportType), reportType, "Unsupported report type")
        };
    }

    private static ReportHeaderDto CreateHeader(string reportType)
    {
        return new ReportHeaderDto
        {
            ProjectName = "E-Commerce Platform Redesign",
            ProjectType = "Web",
            IndustryDomain = "Retail / E-Commerce",
            ReportType = reportType,
            GeneratedAt = GeneratedAt,
            GeneratedBy = "Sarah Johnson"
        };
    }

    private static IReadOnlyList<ReportRecommendationDto> CreateRecommendations()
    {
        return
        [
            new ReportRecommendationDto
            {
                Priority = "High",
                Recommendation = "Hire a DevOps engineer",
                ExpectedImpact = "Reduce delivery risk",
                Category = "Resource"
            },
            new ReportRecommendationDto
            {
                Priority = "Medium",
                Recommendation = "Stabilize requirements before sprint one",
                ExpectedImpact = "Improve predictability",
                Category = "Planning"
            },
            new ReportRecommendationDto
            {
                Priority = "Low",
                Recommendation = "Document KPI baselines for stakeholders",
                ExpectedImpact = "Improve reporting quality",
                Category = "Governance"
            }
        ];
    }
}
