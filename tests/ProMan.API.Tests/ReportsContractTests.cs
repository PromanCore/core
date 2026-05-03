using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Common.Models.Reports;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class ReportsContractTests
{
    [Fact]
    public async Task GenerateRiskAnalysisReport_ShouldMatchContract_AndStoreReportJson()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-risk@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "E-Commerce Platform Redesign", ProjectType.Web, "Retail / E-Commerce");
        await SeedRiskInputDataAsync(factory, project.Id);
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Risk,
            AnalysisStatus.Completed,
            1,
            CreateRiskAnalysisPayload("Hire a DevOps engineer within the first month"),
            "{\"teamDataIncluded\":true}");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Risk Analysis"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["reportType"]!.GetValue<string>().Should().Be("Risk Analysis");
        json["data"]!["header"]!["projectName"]!.GetValue<string>().Should().Be("E-Commerce Platform Redesign");
        json["data"]!["header"]!["reportType"]!.GetValue<string>().Should().Be("Risk Analysis");
        json["data"]!["header"]!["generatedBy"]!.GetValue<string>().Should().Be("Sarah Johnson");
        json["data"]!["inputSummary"]!["projectSize"]!.GetValue<string>().Should().Be("Large");
        json["data"]!["inputSummary"]!["budgetRange"]!.GetValue<string>().Should().Be("500K-1M");
        json["data"]!["analysisResults"]!["overallRiskHealthScore"]!.GetValue<int>().Should().Be(42);
        json["data"]!["analysisResults"]!["totalRisksIdentified"]!.GetValue<int>().Should().Be(2);
        json["data"]!["analysisResults"]!["identifiedRisks"]!.AsArray().Count.Should().Be(2);
        json["data"]!["analysisResults"]!["identifiedRisks"]![0]!["likelihood"]!.GetValue<string>().Should().Be("High");
        json["data"]!["analysisResults"]!["identifiedRisks"]![0]!["impact"]!.GetValue<string>().Should().Be("High");
        json["data"]!["analysisResults"]!["predictiveWarnings"]![0]!["details"]!.GetValue<string>()
            .Should().Be("External dependency delays are likely.");
        json["data"]!["analysisResults"]!["summaryAndRecommendations"]!["actionableRecommendations"]!.AsArray().Count.Should().Be(2);
        json["data"]!["recommendations"]!.AsArray().Count.Should().Be(2);
        json["data"]!["metadata"]!["analysisVersion"]!.GetValue<int>().Should().Be(1);
        json["data"]!["metadata"]!["dataSourcesUsed"]!["teamDataIncluded"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["generatedAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["meta"]!.AsObject().Count.Should().Be(0);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Reports.Should().Contain(report =>
            report.ProjectId == project.Id
            && report.ReportType == ReportType.RiskAnalysis
            && report.ReportContent.Contains("overallRiskHealthScore")
            && report.ReportContent.Contains("Risk Analysis"));
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.ReportGenerated);
    }

    [Fact]
    public async Task GenerateIndividualMemberReport_ShouldRequireMemberId()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-member-required@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Individual Member"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Member ID is required for Individual Member reports");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("memberId");
    }

    [Fact]
    public async Task GenerateIndividualMemberReport_ShouldReturnMemberSpecificContent()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-individual@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "E-Commerce Platform Redesign", ProjectType.Web, "Retail / E-Commerce");
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Lead,
        [
            ("Java", ProficiencyLevel.Expert),
            ("Spring Boot", ProficiencyLevel.Expert),
            ("Docker", ProficiencyLevel.Advanced)
        ]);
        await SeedMemberNoteAsync(factory, member.Id, "Quarterly review", "Shows strong ownership.");
        await SeedMemberNoteAsync(factory, member.Id, "Coaching", "Needs deeper Kubernetes skills.");
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Individual,
            AnalysisStatus.Completed,
            2,
            CreateIndividualAnalysisPayload(),
            null,
            member.Id);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Individual Member",
                memberId = member.Id
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["reportType"]!.GetValue<string>().Should().Be("Individual Member");
        json["data"]!["memberName"]!.GetValue<string>().Should().Be("Alex Chen");
        json["data"]!["memberId"]!.GetValue<string>().Should().Be(member.Id.ToString());
        json["data"]!["inputSummary"]!["role"]!.GetValue<string>().Should().Be("Backend Developer");
        json["data"]!["inputSummary"]!["skills"]!.AsArray().Count.Should().Be(3);
        json["data"]!["inputSummary"]!["notesCount"]!.GetValue<int>().Should().Be(2);
        json["data"]!["analysisResults"]!["skillsAdequacyAssessment"]!["skillBreakdown"]!.AsArray().Count.Should().Be(1);
        json["data"]!["analysisResults"]!["roleFitEvaluation"]!["fitLevel"]!.GetValue<string>().Should().Be("ExcellentFit");
        json["data"]!["analysisResults"]!["roleFitEvaluation"]!["suggestedRoles"]![0]!.GetValue<string>().Should().Be("Backend Lead");
        json["data"]!["analysisResults"]!["performancePotential"]!["growthAreas"]![0]!.GetValue<string>().Should().Be("Kubernetes");
        json["data"]!["analysisResults"]!["developmentRecommendations"]![0]!["timeframe"]!.GetValue<string>().Should().Be("2 months");
        json["data"]!["metadata"]!["analysisVersion"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task GenerateIndividualMemberReport_WhenAnalysisMissing_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-individual-missing-analysis@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert)
        ]);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Individual Member",
                memberId = member.Id
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("No individual analysis exists for this team member. Please run an analysis first");
    }

    [Fact]
    public async Task GenerateFullProjectSummary_ShouldMergeAvailableAnalyses_AndDeduplicateRecommendations()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-summary@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "E-Commerce Platform Redesign", ProjectType.Web, "Retail / E-Commerce", "Platform overhaul");
        await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert),
            ("Spring Boot", ProficiencyLevel.Advanced)
        ]);
        await SeedTeamMemberAsync(factory, project.Id, "Maya Patel", "Frontend Developer", ExperienceLevel.Mid,
        [
            ("React", ProficiencyLevel.Expert),
            ("TypeScript", ProficiencyLevel.Advanced)
        ]);
        await SeedRiskInputDataAsync(factory, project.Id);
        await SeedSuccessInputDataAsync(factory, project.Id);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.Completed, 1, CreateTeamAnalysisPayload("Hire a DevOps engineer"), null);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Risk, AnalysisStatus.Completed, 1, CreateRiskAnalysisPayload("Hire a DevOps engineer"), "{\"teamDataIncluded\":true}");
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Success, AnalysisStatus.Completed, 1, CreateSuccessPredictionPayload("Hire a DevOps engineer"), "{\"teamData\":true,\"riskData\":true}");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Full Project Summary"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["reportType"]!.GetValue<string>().Should().Be("Full Project Summary");
        json["data"]!["analysisResults"]!["teamOptimization"]!.Should().NotBeNull();
        json["data"]!["analysisResults"]!["riskAnalysis"]!.Should().NotBeNull();
        json["data"]!["analysisResults"]!["successPrediction"]!.Should().NotBeNull();
        json["data"]!["analysisResults"]!["teamOptimization"]!["optimizationRecommendations"]![0]!["recommendation"]!
            .GetValue<string>().Should().Be("Hire a DevOps engineer");
        json["data"]!["analysisResults"]!["riskAnalysis"]!["summaryAndRecommendations"]!["actionableRecommendations"]![0]!["recommendation"]!
            .GetValue<string>().Should().Be("Hire a DevOps engineer");
        json["data"]!["analysisResults"]!["successPrediction"]!["improvementRecommendations"]![0]!["recommendation"]!
            .GetValue<string>().Should().Be("Hire a DevOps engineer");
        json["data"]!["metadata"]!["modulesIncluded"]!["teamOptimization"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["metadata"]!["modulesIncluded"]!["riskAnalysis"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["metadata"]!["modulesIncluded"]!["successPrediction"]!.GetValue<bool>().Should().BeTrue();

        var recommendations = json["data"]!["recommendations"]!.AsArray()
            .Select(item => item!["recommendation"]!.GetValue<string>())
            .ToArray();
        recommendations.Should().Contain("Hire a DevOps engineer");
        recommendations.Count(recommendation => recommendation == "Hire a DevOps engineer").Should().Be(1);
    }

    [Fact]
    public async Task GenerateTeamOptimizationReport_ShouldFormatTeamAnalysisData()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-team@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "Project Orion", ProjectType.Web, "Retail");
        await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedTeamMemberAsync(factory, project.Id, "Maya Patel", "Frontend Developer", ExperienceLevel.Mid,
        [
            ("React", ProficiencyLevel.Expert)
        ]);
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Team,
            AnalysisStatus.Completed,
            1,
            CreateTeamAnalysisPayload("Cross-train the team on DevOps practices"),
            null);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Team Optimization"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["reportType"]!.GetValue<string>().Should().Be("Team Optimization");
        json["data"]!["inputSummary"]!["teamSize"]!.GetValue<int>().Should().Be(2);
        json["data"]!["inputSummary"]!["roleDistribution"]!.AsArray().Count.Should().Be(2);
        json["data"]!["analysisResults"]!["compositionBalance"]!["overallScore"]!.GetValue<int>().Should().Be(72);
        json["data"]!["analysisResults"]!["skillCoverage"]!["coverageScore"]!.GetValue<int>().Should().Be(68);
        json["data"]!["analysisResults"]!["capabilityGaps"]!.AsArray().Count.Should().Be(1);
        json["data"]!["analysisResults"]!["teamStrengths"]!.AsArray().Count.Should().BeGreaterThan(0);
        json["data"]!["analysisResults"]!["optimizationRecommendations"]!.AsArray().Count.Should().Be(1);
        json["data"]!["recommendations"]!.AsArray()[0]!["recommendation"]!.GetValue<string>()
            .Should().Be("Cross-train the team on DevOps practices");
    }

    [Fact]
    public async Task GenerateSuccessPredictionReport_ShouldFormatPredictionData()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-success@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "Project Helios", ProjectType.Web, "Retail");
        await SeedSuccessInputDataAsync(factory, project.Id);
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Success,
            AnalysisStatus.Completed,
            3,
            CreateSuccessPredictionPayload("Stabilize requirements before sprint one"),
            "{\"teamData\":true,\"riskData\":true}");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Success Prediction"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["reportType"]!.GetValue<string>().Should().Be("Success Prediction");
        json["data"]!["inputSummary"]!["projectGoalsClarity"]!.GetValue<int>().Should().Be(8);
        json["data"]!["inputSummary"]!["expectedKPIs"]!.AsArray().Count.Should().Be(1);
        json["data"]!["analysisResults"]!["successProbability"]!.GetValue<int>().Should().Be(72);
        json["data"]!["analysisResults"]!["confidenceLevel"]!.GetValue<string>().Should().Be("Medium");
        json["data"]!["analysisResults"]!["keySuccessFactors"]!.AsArray().Count.Should().Be(1);
        json["data"]!["analysisResults"]!["improvementRecommendations"]![0]!["recommendation"]!.GetValue<string>()
            .Should().Be("Stabilize requirements before sprint one");
        json["data"]!["analysisResults"]!["expectedDeliveryConfidence"]!["qualityTargetsMet"]!.GetValue<string>().Should().Be("High");
        json["data"]!["metadata"]!["analysisVersion"]!.GetValue<int>().Should().Be(3);
        json["data"]!["metadata"]!["dataSourcesUsed"]!["teamData"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["metadata"]!["dataSourcesUsed"]!["riskData"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task GenerateReport_WithInvalidReportType_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-invalid-type@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Portfolio Summary"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be(
            "Invalid report type. Allowed values: Individual Member, Team Optimization, Risk Analysis, Success Prediction, Full Project Summary");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("reportType");
    }

    [Fact]
    public async Task GenerateReport_WhenRequiredAnalysisDoesNotExist_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-missing-analysis@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Risk Analysis"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be(
            "No Risk Analysis analysis exists for this project. Please run the analysis first");
    }

    [Fact]
    public async Task GenerateFullProjectSummary_WhenNoAnalysesExist_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-summary-empty@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/reports",
            AuthTestHelpers.CreateJsonContent(new
            {
                reportType = "Full Project Summary"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be(
            "No analyses available for this project. Please complete at least one analysis before generating a summary report");
    }

    [Fact]
    public async Task GetReport_ShouldReturnStoredReportContent()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-get@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var report = await SeedReportAsync(factory, project.Id, ReportType.RiskAnalysis, null, "Sarah Johnson");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{report.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["reportId"]!.GetValue<string>().Should().Be(report.Id.ToString());
        json["data"]!["reportType"]!.GetValue<string>().Should().Be("Risk Analysis");
        json["data"]!["analysisResults"]!["overallRiskHealthScore"]!.GetValue<int>().Should().Be(42);
    }

    [Fact]
    public async Task GetReport_ShouldReturnSameFullStoredSnapshotUsedByPdfExport()
    {
        var pdfGenerationService = new CapturingPdfGenerationService();
        await using var factory = CreateFactory(pdfGenerationService);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-get-pdf-parity@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var generatedAt = new DateTime(2025, 1, 25, 10, 30, 0, DateTimeKind.Utc);
        var reportContent = ReportJsonHelper.SerializeContent(new ReportContentDto
        {
            ReportType = "Individual Member",
            MemberId = Guid.NewGuid(),
            MemberName = "Alex Chen",
            Header = new ReportHeaderDto
            {
                ProjectName = "Project Atlas",
                ProjectType = "Web",
                IndustryDomain = "Retail",
                ReportType = "Individual Member",
                GeneratedAt = generatedAt,
                GeneratedBy = "Sarah Johnson"
            },
            InputSummary = ReportJsonHelper.ToElement(new { memberName = "Alex Chen" }),
            AnalysisResults = ReportJsonHelper.ToElement(new
            {
                skillsAdequacyAssessment = new
                {
                    overallScore = 85,
                    details = "Strong technical proficiency",
                    skillBreakdown = new[]
                    {
                        new { skillName = "Java", adequacy = "Expert", notes = "Excellent project alignment" }
                    }
                },
                roleFitEvaluation = new
                {
                    fitScore = 90,
                    fitLevel = "ExcellentFit",
                    details = "Excellent fit for the current role",
                    suggestedRoles = new[] { "Backend Lead" }
                },
                performancePotential = new
                {
                    potentialLevel = "High",
                    details = "High growth potential",
                    growthAreas = new[] { "Kubernetes" }
                },
                developmentRecommendations = new[]
                {
                    new
                    {
                        priority = "High",
                        recommendation = "Complete Kubernetes certification",
                        expectedImpact = "Improves deployment autonomy",
                        timeframe = "2 months"
                    }
                },
                summary = "Alex is a strong backend engineer."
            }),
            Recommendations =
            [
                new ReportRecommendationDto
                {
                    Priority = "High",
                    Recommendation = "Complete Kubernetes certification",
                    ExpectedImpact = "Improves deployment autonomy",
                    Category = "Skills"
                }
            ],
            Metadata = ReportJsonHelper.ToElement(new { analysisVersion = 2, partialResponse = false }),
            GeneratedAt = generatedAt
        });
        var report = await SeedReportAsync(
            factory,
            project.Id,
            ReportType.IndividualMember,
            null,
            "Sarah Johnson",
            generatedAt,
            "Alex Chen",
            reportContent: reportContent);

        var viewResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{report.Id}");

        viewResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var viewJson = await AuthTestHelpers.ReadJsonAsync(viewResponse);
        viewJson["data"]!["analysisResults"]!["skillsAdequacyAssessment"]!["skillBreakdown"]![0]!["skillName"]!
            .GetValue<string>().Should().Be("Java");
        viewJson["data"]!["analysisResults"]!["roleFitEvaluation"]!["suggestedRoles"]![0]!
            .GetValue<string>().Should().Be("Backend Lead");
        viewJson["data"]!["analysisResults"]!["performancePotential"]!["growthAreas"]![0]!
            .GetValue<string>().Should().Be("Kubernetes");
        viewJson["data"]!["analysisResults"]!["developmentRecommendations"]![0]!["timeframe"]!
            .GetValue<string>().Should().Be("2 months");

        var exportResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{report.Id}/export/pdf");

        exportResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        pdfGenerationService.CapturedReport.Should().NotBeNull();
        pdfGenerationService.CapturedReport!.AnalysisResults.GetRawText()
            .Should().Be(viewJson["data"]!["analysisResults"]!.ToJsonString());
        pdfGenerationService.CapturedReport.Recommendations
            .Should().BeEquivalentTo(
                viewJson["data"]!["recommendations"]!.Deserialize<IReadOnlyList<ReportRecommendationDto>>(
                    ReportJsonHelper.JsonOptions));
    }

    [Fact]
    public async Task GetReport_WhenMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-get-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Report not found");
    }

    [Fact]
    public async Task GetReport_WhenReportBelongsToAnotherProject_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var firstSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-get-owner-a@example.com");
        var secondSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-get-owner-b@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, firstSession.AccessToken);
        var firstProject = await SeedProjectAsync(factory, firstSession.UserId);
        var secondProject = await SeedProjectAsync(factory, secondSession.UserId);
        var report = await SeedReportAsync(factory, secondProject.Id, ReportType.RiskAnalysis, null, "Sarah Johnson");

        var response = await authorizedClient.GetAsync($"/api/projects/{firstProject.Id}/reports/{report.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Report not found");
    }

    [Fact]
    public async Task GetReportHistory_ShouldSupportPagination_AndReportTypeFiltering()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-history@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedReportAsync(factory, project.Id, ReportType.RiskAnalysis, null, "Sarah Johnson", DateTime.UtcNow.AddMinutes(-10));
        await SeedReportAsync(factory, project.Id, ReportType.IndividualMember, member.Id, "Sarah Johnson", DateTime.UtcNow.AddMinutes(-5), member.Name);
        await SeedReportAsync(factory, project.Id, ReportType.FullProjectSummary, null, "Sarah Johnson", DateTime.UtcNow.AddMinutes(-1));

        var response = await authorizedClient.GetAsync(
            $"/api/projects/{project.Id}/reports?reportType=Individual%20Member&page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(1);
        json["data"]![0]!["reportType"]!.GetValue<string>().Should().Be("Individual Member");
        json["data"]![0]!["memberName"]!.GetValue<string>().Should().Be("Alex Chen");
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(1);
        json["meta"]!["page"]!.GetValue<int>().Should().Be(1);
        json["meta"]!["pageSize"]!.GetValue<int>().Should().Be(10);
        json["meta"]!["totalPages"]!.GetValue<int>().Should().Be(1);
    }

    [Fact]
    public async Task GetReportHistory_WithInvalidFilter_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-history-invalid-filter@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports?reportType=Portfolio");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be(
            "Invalid report type filter. Allowed values: Individual Member, Team Optimization, Risk Analysis, Success Prediction, Full Project Summary");
    }

    [Fact]
    public async Task GetReportHistory_WithInvalidPagination_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-history-invalid-pagination@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports?page=0&pageSize=101");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid pagination parameters");
    }

    [Fact]
    public async Task GetReportHistory_WhenNoReportsExist_ShouldReturnEmptyArray()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-history-empty@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(0);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(0);
        json["meta"]!["page"]!.GetValue<int>().Should().Be(1);
        json["meta"]!["pageSize"]!.GetValue<int>().Should().Be(10);
        json["meta"]!["totalPages"]!.GetValue<int>().Should().Be(0);
    }

    [Fact]
    public async Task DeleteReport_ShouldRemoveOnlyReport_AndKeepAnalysisData()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-delete@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var analysis = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Risk,
            AnalysisStatus.Completed,
            1,
            CreateRiskAnalysisPayload("Introduce weekly risk reviews"),
            "{\"teamDataIncluded\":false}");
        var report = await SeedReportAsync(factory, project.Id, ReportType.RiskAnalysis, null, "Sarah Johnson");

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/reports/{report.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>().Should().Be("Report deleted successfully");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Reports.Should().NotContain(item => item.Id == report.Id);
        dbContext.AnalysisResults.Should().Contain(item => item.Id == analysis.Id);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.ReportDeleted);
    }

    [Fact]
    public async Task DeleteReport_WhenMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-delete-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/reports/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Report not found");
    }

    [Fact]
    public async Task DeleteReport_WhenReportBelongsToAnotherProject_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var firstSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-delete-owner-a@example.com");
        var secondSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-delete-owner-b@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, firstSession.AccessToken);
        var firstProject = await SeedProjectAsync(factory, firstSession.UserId);
        var secondProject = await SeedProjectAsync(factory, secondSession.UserId);
        var report = await SeedReportAsync(factory, secondProject.Id, ReportType.RiskAnalysis, null, "Sarah Johnson");

        var response = await authorizedClient.DeleteAsync($"/api/projects/{firstProject.Id}/reports/{report.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Report not found");
    }

    [Fact]
    public async Task ExportReportAsPdf_ShouldReturnPdfWithExpectedHeaders()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-export@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "Project Atlas");
        var generatedAt = new DateTime(2025, 1, 25, 10, 30, 0, DateTimeKind.Utc);
        var report = await SeedReportAsync(
            factory,
            project.Id,
            ReportType.RiskAnalysis,
            null,
            "Sarah Johnson",
            generatedAt,
            projectName: "E-Commerce Platform Redesign");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{report.Id}/export/pdf");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/pdf");
        response.Content.Headers.ContentDisposition.Should().NotBeNull();
        response.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");

        var fileName = response.Content.Headers.ContentDisposition.FileNameStar
                       ?? response.Content.Headers.ContentDisposition.FileName;
        fileName?.Trim('"').Should().Be("ProMan_RiskAnalysis_E-Commerce_Platform_Redesign_20250125.pdf");

        var content = await response.Content.ReadAsByteArrayAsync();
        content.Should().NotBeEmpty();
        content.Take(4).Should().Equal("%PDF"u8.ToArray());
    }

    [Fact]
    public async Task ExportReportAsPdf_WhenReportMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-export-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{Guid.NewGuid()}/export/pdf");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Report not found");
    }

    [Fact]
    public async Task ExportReportAsPdf_WhenReportContentIsCorrupted_ShouldReturnInternalServerError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-export-corrupted@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var report = await SeedReportAsync(
            factory,
            project.Id,
            ReportType.RiskAnalysis,
            null,
            "Sarah Johnson",
            reportContent: "{ invalid-json");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{report.Id}/export/pdf");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Report content is unavailable for export");
    }

    [Fact]
    public async Task ExportReportAsPdf_WhenPdfGenerationFails_ShouldReturnInternalServerError()
    {
        await using var factory = CreateFactory(new ThrowingPdfGenerationService());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-export-failure@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var report = await SeedReportAsync(factory, project.Id, ReportType.RiskAnalysis, null, "Sarah Johnson");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{report.Id}/export/pdf");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Failed to generate PDF. Please try again");
    }

    [Fact]
    public async Task ExportReportAsPdf_WhenPdfExceedsSizeLimit_ShouldReturnInternalServerError()
    {
        await using var factory = CreateFactory(new OversizedPdfGenerationService());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "report-export-oversized@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var report = await SeedReportAsync(factory, project.Id, ReportType.RiskAnalysis, null, "Sarah Johnson");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/reports/{report.Id}/export/pdf");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Report is too large to export. Please contact support");
    }

    private static WebApplicationFactory<Program> CreateFactory(IPdfGenerationService pdfGenerationService)
    {
        return new TestApplicationFactory().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IPdfGenerationService>();
                services.AddSingleton<IPdfGenerationService>(pdfGenerationService);
            });
        });
    }

    private static HttpClient CreateAuthorizedClient(WebApplicationFactory<Program> factory, string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    private static async Task<Project> SeedProjectAsync(
        WebApplicationFactory<Program> factory,
        Guid ownerId,
        string projectName = "Project Atlas",
        ProjectType? projectType = ProjectType.Web,
        string? industryDomain = "Retail",
        string? description = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = projectName,
            ProjectType = projectType,
            IndustryDomain = industryDomain,
            Description = description,
            Status = ProjectStatus.Active
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task<TeamMember> SeedTeamMemberAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        string name,
        string? role = null,
        ExperienceLevel? experienceLevel = null,
        IEnumerable<(string SkillName, ProficiencyLevel? ProficiencyLevel)>? skills = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var member = new TeamMember
        {
            ProjectId = projectId,
            Name = name,
            Role = role,
            ExperienceLevel = experienceLevel,
            Skills = (skills ?? [])
                .Select(skill => new Skill
                {
                    SkillName = skill.SkillName,
                    ProficiencyLevel = skill.ProficiencyLevel
                })
                .ToList()
        };

        dbContext.TeamMembers.Add(member);
        var project = await dbContext.Projects.FirstAsync(item => item.Id == projectId);
        project.TeamMemberCount += 1;
        await dbContext.SaveChangesAsync();
        return member;
    }

    private static async Task SeedMemberNoteAsync(
        WebApplicationFactory<Program> factory,
        Guid memberId,
        string title,
        string content)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.FollowUpNotes.Add(new FollowUpNote
        {
            MemberId = memberId,
            Title = title,
            Content = content
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedRiskInputDataAsync(WebApplicationFactory<Program> factory, Guid projectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.RiskInputData.Add(new RiskInputData
        {
            ProjectId = projectId,
            ProjectType = ProjectType.Web,
            ProjectSize = ProjectSize.Large,
            IndustryDomain = "Retail / E-Commerce",
            BudgetRange = BudgetRange.From500KTo1M,
            TimelineDuration = TimelineDuration.From6To12Months,
            ResourceAvailability = ResourceAvailability.Adequate,
            TeamExperienceLevel = TeamExperienceLevel.Mixed,
            TechnologyComplexity = TechnologyComplexity.VeryHigh,
            ExternalDependenciesCount = 5
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedSuccessInputDataAsync(WebApplicationFactory<Program> factory, Guid projectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.SuccessInputData.Add(new SuccessInputData
        {
            ProjectId = projectId,
            ProjectGoalsClarity = 8,
            RequirementsStability = 7,
            StakeholderInvolvement = StakeholderInvolvement.High,
            TeamCapabilityAlignment = 7,
            ToolTechnologyReadiness = 6,
            RiskMitigationPlanning = RiskMitigationPlanning.Moderate,
            HistoricalPerformance = HistoricalPerformance.Good,
            QualityBenchmarks = 8,
            ExpectedKPIs =
            [
                new ExpectedKPI
                {
                    KpiName = "Page Load Time",
                    TargetValue = "< 2s",
                    Unit = "seconds"
                }
            ]
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task<AnalysisResult> SeedAnalysisResultAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        AnalysisType analysisType,
        AnalysisStatus status,
        int version,
        string resultData,
        string? dataSourcesUsed,
        Guid? memberId = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var analysis = new AnalysisResult
        {
            ProjectId = projectId,
            MemberId = memberId,
            AnalysisType = analysisType,
            Status = status,
            Version = version,
            ResultData = resultData,
            DataSourcesUsed = dataSourcesUsed,
            PartialResponse = false,
            CreatedAt = createdAt ?? DateTime.UtcNow,
            UpdatedAt = updatedAt ?? createdAt ?? DateTime.UtcNow
        };

        dbContext.AnalysisResults.Add(analysis);
        await dbContext.SaveChangesAsync();
        return analysis;
    }

    private static async Task<Report> SeedReportAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        ReportType reportType,
        Guid? memberId,
        string generatedBy,
        DateTime? generatedAt = null,
        string? memberName = null,
        string? projectName = null,
        string? reportContent = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var effectiveGeneratedAt = generatedAt ?? DateTime.UtcNow;
        var effectiveReportType = reportType switch
        {
            ReportType.IndividualMember => "Individual Member",
            ReportType.TeamOptimization => "Team Optimization",
            ReportType.RiskAnalysis => "Risk Analysis",
            ReportType.SuccessPrediction => "Success Prediction",
            ReportType.FullProjectSummary => "Full Project Summary",
            _ => reportType.ToString()
        };

        var content = new ReportContentDto
        {
            ReportType = effectiveReportType,
            MemberId = memberId,
            MemberName = memberName,
            Header = new ReportHeaderDto
            {
                ProjectName = projectName ?? "Project Atlas",
                ProjectType = "Web",
                IndustryDomain = "Retail",
                ReportType = effectiveReportType,
                GeneratedAt = effectiveGeneratedAt,
                GeneratedBy = generatedBy
            },
            InputSummary = ReportJsonHelper.ToElement(new { projectSize = "Large" }),
            AnalysisResults = ReportJsonHelper.ToElement(new
            {
                overallRiskHealthScore = 42,
                totalRisksIdentified = 2
            }),
            Recommendations =
            [
                new ReportRecommendationDto
                {
                    Priority = "High",
                    Recommendation = "Hire a DevOps engineer",
                    ExpectedImpact = "Reduce delivery risk",
                    Category = "Resource"
                }
            ],
            Metadata = ReportJsonHelper.ToElement(new
            {
                analysisVersion = 1,
                partialResponse = false
            }),
            GeneratedAt = effectiveGeneratedAt
        };

        var report = new Report
        {
            ProjectId = projectId,
            MemberId = memberId,
            ReportType = reportType,
            ReportContent = reportContent ?? ReportJsonHelper.SerializeContent(content),
            GeneratedAt = effectiveGeneratedAt
        };

        dbContext.Reports.Add(report);
        await dbContext.SaveChangesAsync();
        return report;
    }

    private static string CreateIndividualAnalysisPayload()
    {
        var payload = new IndividualAnalysisResponseDto
        {
            SkillsAdequacyAssessment = new IndividualSkillsAdequacyAssessmentDto
            {
                OverallScore = 85,
                Details = "Strong technical proficiency",
                SkillBreakdown =
                [
                    new IndividualSkillBreakdownItemDto
                    {
                        SkillName = "Java",
                        Adequacy = "Expert",
                        Notes = "Excellent project alignment"
                    }
                ]
            },
            RoleFitEvaluation = new IndividualRoleFitEvaluationDto
            {
                FitScore = 90,
                FitLevel = "ExcellentFit",
                Details = "Excellent fit for the current role",
                SuggestedRoles = ["Backend Lead"]
            },
            PerformancePotential = new IndividualPerformancePotentialDto
            {
                PotentialLevel = "High",
                Details = "High growth potential",
                GrowthAreas = ["Kubernetes"]
            },
            DevelopmentRecommendations =
            [
                new IndividualDevelopmentRecommendationDto
                {
                    Priority = "High",
                    Recommendation = "Complete Kubernetes certification",
                    ExpectedImpact = "Improves deployment autonomy",
                    Timeframe = "2 months"
                }
            ],
            ConfidenceLevel = "High",
            Summary = "Alex is a strong backend engineer."
        };

        return JsonSerializer.Serialize(payload);
    }

    private static string CreateTeamAnalysisPayload(string recommendation)
    {
        var payload = new TeamAnalysisResponseDto
        {
            TeamCompositionBalance = new TeamCompositionBalanceDto
            {
                OverallScore = 72,
                Details = "Balanced composition",
                RoleBalance = "Good",
                ExperienceBalance = "Good"
            },
            SkillCoverageAnalysis = new TeamSkillCoverageAnalysisDto
            {
                CoverageScore = 68,
                WellCoveredSkills = ["Java", "React"],
                Gaps = ["DevOps & Infrastructure"],
                Redundancies = []
            },
            CapabilityGaps =
            [
                new TeamCapabilityGapDto
                {
                    GapName = "DevOps Capability Gap",
                    Severity = "High",
                    Description = "No dedicated DevOps coverage",
                    Recommendation = recommendation
                }
            ],
            TeamStrengths = ["Strong Java/Spring Boot backend foundation"],
            OptimizationRecommendations =
            [
                new TeamOptimizationRecommendationDto
                {
                    Priority = "High",
                    Recommendation = recommendation,
                    ExpectedImpact = "Improve infrastructure reliability"
                }
            ],
            Summary = "The team has strong foundations but lacks DevOps depth."
        };

        return JsonSerializer.Serialize(payload);
    }

    private static string CreateRiskAnalysisPayload(string recommendation)
    {
        var payload = new RiskAnalysisResponseDto
        {
            OverallRiskHealthScore = 42,
            IdentifiedRisks =
            [
                new IdentifiedRiskDto
                {
                    RiskName = "Legacy System Migration Complexity",
                    Level = "Critical",
                    Category = "Technical",
                    Likelihood = "High",
                    Impact = "High",
                    Description = "Migration risk is high.",
                    MitigationRecommendation = "Adopt a phased migration plan."
                },
                new IdentifiedRiskDto
                {
                    RiskName = "DevOps Capability Gap",
                    Level = "High",
                    Category = "Resource",
                    Likelihood = "Medium",
                    Impact = "High",
                    Description = "DevOps expertise is missing.",
                    MitigationRecommendation = recommendation
                }
            ],
            PredictiveWarnings =
            [
                new RiskPredictiveWarningDto
                {
                    Warning = "High probability of schedule extension",
                    Severity = "Warning",
                    Details = "External dependency delays are likely."
                }
            ],
            SummaryAndRecommendations = new RiskSummaryAndRecommendationsDto
            {
                Summary = "The project carries elevated delivery risk.",
                ActionableRecommendations =
                [
                    new RiskActionableRecommendationDto
                    {
                        Priority = "High",
                        Recommendation = recommendation,
                        ExpectedImpact = "Reduces the most likely delivery bottleneck"
                    },
                    new RiskActionableRecommendationDto
                    {
                        Priority = "Medium",
                        Recommendation = "Implement circuit breakers for external integrations",
                        ExpectedImpact = "Improves resilience against outages"
                    }
                ]
            }
        };

        return JsonSerializer.Serialize(payload);
    }

    private static string CreateSuccessPredictionPayload(string recommendation)
    {
        var payload = new SuccessPredictionResponseDto
        {
            SuccessProbability = 72,
            ConfidenceLevel = "Medium",
            KeySuccessFactors =
            [
                new SuccessFactorDto
                {
                    Factor = "Strong stakeholder engagement",
                    Impact = "High",
                    Details = "Fast decision-making culture"
                }
            ],
            KeyRiskFactors =
            [
                new SuccessFactorDto
                {
                    Factor = "Infrastructure capability gap",
                    Impact = "Medium",
                    Details = "DevOps gap can slow delivery"
                }
            ],
            ImprovementRecommendations =
            [
                new SuccessImprovementRecommendationDto
                {
                    Priority = "High",
                    Recommendation = recommendation,
                    ExpectedImpactOnSuccess = "Raises delivery confidence"
                }
            ],
            ExpectedDeliveryConfidence = new SuccessExpectedDeliveryConfidenceDto
            {
                OnTimeDelivery = "Medium",
                OnBudget = "Medium",
                QualityTargetsMet = "High"
            },
            Summary = "The project has a favorable success outlook with targeted improvements."
        };

        return JsonSerializer.Serialize(payload);
    }

    private sealed class ThrowingPdfGenerationService : IPdfGenerationService
    {
        public Task<byte[]> GeneratePdfAsync(ReportContentDto report)
        {
            throw new InvalidOperationException("QuestPDF failed.");
        }
    }

    private sealed class OversizedPdfGenerationService : IPdfGenerationService
    {
        public Task<byte[]> GeneratePdfAsync(ReportContentDto report)
        {
            return Task.FromResult(new byte[50 * 1024 * 1024 + 1]);
        }
    }

    private sealed class CapturingPdfGenerationService : IPdfGenerationService
    {
        public ReportContentDto? CapturedReport { get; private set; }

        public Task<byte[]> GeneratePdfAsync(ReportContentDto report)
        {
            CapturedReport = report;
            return Task.FromResult("%PDF captured report"u8.ToArray());
        }
    }
}
