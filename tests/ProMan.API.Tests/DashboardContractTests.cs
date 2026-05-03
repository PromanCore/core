using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Dashboard.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class DashboardContractTests
{
    [Fact]
    public async Task GetDashboard_ShouldMatchContract_ForFullyPopulatedProject()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "dashboard-full@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var projectId = await SeedFullyPopulatedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["projectOverview"]!["projectId"]!.GetValue<string>().Should().Be(projectId.ToString());
        json["data"]!["projectOverview"]!["projectName"]!.GetValue<string>().Should().Be("E-Commerce Platform Redesign");
        json["data"]!["projectOverview"]!["status"]!.GetValue<string>().Should().Be("Active");
        json["data"]!["projectOverview"]!["projectType"]!.GetValue<string>().Should().Be("Web");
        json["data"]!["projectOverview"]!["industryDomain"]!.GetValue<string>().Should().Be("Retail / E-Commerce");
        json["data"]!["projectOverview"]!["startDate"]!.GetValue<string>().Should().Be("2025-02-01");
        json["data"]!["projectOverview"]!["expectedEndDate"]!.GetValue<string>().Should().Be("2025-09-30");

        json["data"]!["teamSummary"]!["totalMembers"]!.GetValue<int>().Should().Be(4);
        json["data"]!["teamSummary"]!["roleDistribution"]!.AsArray().Count.Should().Be(4);
        json["data"]!["teamSummary"]!["roleDistribution"]!.AsArray()
            .Should().Contain(item => item!["role"]!.GetValue<string>() == "Unassigned" && item["count"]!.GetValue<int>() == 1);
        json["data"]!["teamSummary"]!["experienceLevelDistribution"]!.AsArray().Count.Should().Be(4);
        json["data"]!["teamSummary"]!["topSkills"]![0]!["skillName"]!.GetValue<string>().Should().Be("React");
        json["data"]!["teamSummary"]!["topSkills"]![0]!["memberCount"]!.GetValue<int>().Should().Be(2);

        json["data"]!["teamOptimizationStatus"]!["status"]!.GetValue<string>().Should().Be("completed");
        json["data"]!["teamOptimizationStatus"]!["latestAnalysisVersion"]!.GetValue<int>().Should().Be(2);
        json["data"]!["teamOptimizationStatus"]!["latestCompletedAnalysisId"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["teamOptimizationStatus"]!["totalAnalysesPerformed"]!.GetValue<int>().Should().Be(2);
        json["data"]!["teamOptimizationStatus"]!["latestTeamHighlights"]!["teamStrengths"]!.AsArray().Count.Should().Be(3);
        json["data"]!["teamOptimizationStatus"]!["latestTeamHighlights"]!["topGaps"]![0]!.GetValue<string>().Should().Be("DevOps & Infrastructure");

        json["data"]!["riskAnalysisStatus"]!["status"]!.GetValue<string>().Should().Be("completed");
        json["data"]!["riskAnalysisStatus"]!["riskDataEntered"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["riskAnalysisStatus"]!["latestAnalysisVersion"]!.GetValue<int>().Should().Be(1);
        json["data"]!["riskAnalysisStatus"]!["totalAnalysesPerformed"]!.GetValue<int>().Should().Be(1);
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"]!["riskHealthScore"]!.GetValue<int>().Should().Be(42);
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"]!["totalRisksIdentified"]!.GetValue<int>().Should().Be(4);
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"]!["risksByLevel"]!["critical"]!.GetValue<int>().Should().Be(1);
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"]!["risksByLevel"]!["high"]!.GetValue<int>().Should().Be(2);
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"]!["risksByLevel"]!["medium"]!.GetValue<int>().Should().Be(1);
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"]!["risksByLevel"]!["low"]!.GetValue<int>().Should().Be(0);
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"]!["topRisks"]![0]!["name"]!.GetValue<string>()
            .Should().Be("Legacy System Migration Complexity");

        json["data"]!["successPredictionStatus"]!["status"]!.GetValue<string>().Should().Be("completed");
        json["data"]!["successPredictionStatus"]!["successDataEntered"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["successPredictionStatus"]!["latestPredictionVersion"]!.GetValue<int>().Should().Be(1);
        json["data"]!["successPredictionStatus"]!["totalPredictionsPerformed"]!.GetValue<int>().Should().Be(1);
        json["data"]!["successPredictionStatus"]!["latestPredictionHighlights"]!["successProbability"]!.GetValue<int>().Should().Be(72);
        json["data"]!["successPredictionStatus"]!["latestPredictionHighlights"]!["confidenceLevel"]!.GetValue<string>().Should().Be("Medium");
        json["data"]!["successPredictionStatus"]!["latestPredictionHighlights"]!["topSuccessFactors"]!.AsArray().Count.Should().Be(3);
        json["data"]!["successPredictionStatus"]!["latestPredictionHighlights"]!["topRiskFactors"]!.AsArray().Count.Should().Be(3);
        json["data"]!["successPredictionStatus"]!["latestPredictionHighlights"]!["dataSourcesUsed"]!["teamData"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["successPredictionStatus"]!["latestPredictionHighlights"]!["dataSourcesUsed"]!["riskData"]!.GetValue<bool>().Should().BeTrue();

        json["data"]!["reportingSummary"]!["totalReportsGenerated"]!.GetValue<int>().Should().Be(3);
        json["data"]!["reportingSummary"]!["reportsByType"]!["individualMember"]!.GetValue<int>().Should().Be(1);
        json["data"]!["reportingSummary"]!["reportsByType"]!["teamOptimization"]!.GetValue<int>().Should().Be(0);
        json["data"]!["reportingSummary"]!["reportsByType"]!["riskAnalysis"]!.GetValue<int>().Should().Be(1);
        json["data"]!["reportingSummary"]!["reportsByType"]!["successPrediction"]!.GetValue<int>().Should().Be(0);
        json["data"]!["reportingSummary"]!["reportsByType"]!["fullProjectSummary"]!.GetValue<int>().Should().Be(1);

        json["data"]!["recentActivity"]!.AsArray().Count.Should().Be(10);
        json["data"]!["recentActivity"]![0]!["activityType"]!.GetValue<string>().Should().Be("report_generated");
        json["data"]!["recentActivity"]![0]!["description"]!.GetValue<string>().Should().Be("Report generated: Full Project Summary");
        json["data"]!["recentActivity"]![9]!["activityType"]!.GetValue<string>().Should().Be("individual_analysis_completed");
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetDashboard_ShouldReturnEmptyContract_ForBrandNewProject()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "dashboard-empty@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var projectId = await SeedProjectAsync(factory, session.UserId, "New Project");

        var response = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["projectOverview"]!["projectId"]!.GetValue<string>().Should().Be(projectId.ToString());
        json["data"]!["teamSummary"]!["totalMembers"]!.GetValue<int>().Should().Be(0);
        json["data"]!["teamSummary"]!["roleDistribution"]!.AsArray().Count.Should().Be(0);
        json["data"]!["teamSummary"]!["experienceLevelDistribution"]!.AsArray().Count.Should().Be(0);
        json["data"]!["teamSummary"]!["topSkills"]!.AsArray().Count.Should().Be(0);
        json["data"]!["teamOptimizationStatus"]!["status"]!.GetValue<string>().Should().Be("not_started");
        json["data"]!["teamOptimizationStatus"]!["latestCompletedAnalysisId"].Should().BeNull();
        json["data"]!["teamOptimizationStatus"]!["latestTeamHighlights"].Should().BeNull();
        json["data"]!["riskAnalysisStatus"]!["status"]!.GetValue<string>().Should().Be("not_started");
        json["data"]!["riskAnalysisStatus"]!["riskDataEntered"]!.GetValue<bool>().Should().BeFalse();
        json["data"]!["riskAnalysisStatus"]!["latestRiskHighlights"].Should().BeNull();
        json["data"]!["successPredictionStatus"]!["status"]!.GetValue<string>().Should().Be("not_started");
        json["data"]!["successPredictionStatus"]!["successDataEntered"]!.GetValue<bool>().Should().BeFalse();
        json["data"]!["successPredictionStatus"]!["latestPredictionHighlights"].Should().BeNull();
        json["data"]!["reportingSummary"]!["totalReportsGenerated"]!.GetValue<int>().Should().Be(0);
        json["data"]!["reportingSummary"]!["reportsByType"]!["individualMember"]!.GetValue<int>().Should().Be(0);
        json["data"]!["reportingSummary"]!["latestReportDate"].Should().BeNull();
        json["data"]!["recentActivity"]!.AsArray().Count.Should().Be(0);

        var rawJson = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(rawJson);
        var data = document.RootElement.GetProperty("data");
        var projectOverview = data.GetProperty("projectOverview");
        projectOverview.TryGetProperty("projectType", out var projectTypeProperty).Should().BeTrue();
        projectTypeProperty.ValueKind.Should().Be(JsonValueKind.Null);
        projectOverview.TryGetProperty("industryDomain", out var industryDomainProperty).Should().BeTrue();
        industryDomainProperty.ValueKind.Should().Be(JsonValueKind.Null);
        projectOverview.TryGetProperty("startDate", out var startDateProperty).Should().BeTrue();
        startDateProperty.ValueKind.Should().Be(JsonValueKind.Null);
        projectOverview.TryGetProperty("expectedEndDate", out var expectedEndDateProperty).Should().BeTrue();
        expectedEndDateProperty.ValueKind.Should().Be(JsonValueKind.Null);
        data.GetProperty("teamOptimizationStatus").GetProperty("latestTeamHighlights").ValueKind.Should().Be(JsonValueKind.Null);
        data.GetProperty("teamOptimizationStatus").GetProperty("latestCompletedAnalysisId").ValueKind.Should().Be(JsonValueKind.Null);
        data.GetProperty("riskAnalysisStatus").GetProperty("latestRiskHighlights").ValueKind.Should().Be(JsonValueKind.Null);
        data.GetProperty("successPredictionStatus").GetProperty("latestPredictionHighlights").ValueKind.Should().Be(JsonValueKind.Null);
        data.GetProperty("reportingSummary").GetProperty("latestReportDate").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetDashboard_ShouldUseCache_OnSecondRequest()
    {
        var fakeDashboardService = new CountingDashboardService();

        await using var factory = CreateFactory(fakeDashboardService);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "dashboard-cache@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var projectId = await SeedProjectAsync(factory, session.UserId, "Cache Project");

        var firstResponse = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");
        var secondResponse = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var firstJson = await AuthTestHelpers.ReadJsonAsync(firstResponse);
        var secondJson = await AuthTestHelpers.ReadJsonAsync(secondResponse);
        firstJson["data"]!["teamSummary"]!["totalMembers"]!.GetValue<int>().Should().Be(1);
        secondJson["data"]!["teamSummary"]!["totalMembers"]!.GetValue<int>().Should().Be(1);
        fakeDashboardService.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetDashboard_ShouldRespondFaster_WhenServedFromCache()
    {
        var slowDashboardService = new SlowDashboardService(TimeSpan.FromMilliseconds(250));

        await using var factory = CreateFactory(slowDashboardService);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "dashboard-cache-timing@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var projectId = await SeedProjectAsync(factory, session.UserId, "Timing Project");

        var stopwatch = Stopwatch.StartNew();
        var firstResponse = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");
        stopwatch.Stop();
        var firstDuration = stopwatch.Elapsed;

        stopwatch.Restart();
        var secondResponse = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");
        stopwatch.Stop();
        var secondDuration = stopwatch.Elapsed;

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        firstDuration.Should().BeGreaterThan(TimeSpan.FromMilliseconds(200));
        secondDuration.Should().BeLessThan(firstDuration);
        slowDashboardService.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetDashboard_ShouldInvalidateCache_WhenProjectActivityIsLogged()
    {
        var fakeDashboardService = new CountingDashboardService();

        await using var factory = CreateFactory(fakeDashboardService);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "dashboard-invalidate@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var projectId = await SeedProjectAsync(factory, session.UserId, "Invalidate Project");

        var firstResponse = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var updateResponse = await authorizedClient.PutAsync($"/api/projects/{projectId}", AuthTestHelpers.CreateJsonContent(new
        {
            description = "Updated scope"
        }));

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondResponse = await authorizedClient.GetAsync($"/api/projects/{projectId}/dashboard");
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondJson = await AuthTestHelpers.ReadJsonAsync(secondResponse);
        secondJson["data"]!["teamSummary"]!["totalMembers"]!.GetValue<int>().Should().Be(2);
        fakeDashboardService.CallCount.Should().Be(2);
    }

    private static WebApplicationFactory<Program> CreateFactory(IDashboardService dashboardService)
    {
        return new TestApplicationFactory().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDashboardService>();
                services.AddSingleton(dashboardService);
            });
        });
    }

    private static HttpClient CreateAuthorizedClient(WebApplicationFactory<Program> factory, string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    private static async Task<Guid> SeedProjectAsync(
        WebApplicationFactory<Program> factory,
        Guid ownerId,
        string projectName)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            ProjectName = projectName,
            Status = ProjectStatus.Active
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();

        return project.Id;
    }

    private static async Task<Guid> SeedFullyPopulatedProjectAsync(WebApplicationFactory<Program> factory, Guid ownerId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var projectId = Guid.NewGuid();
        dbContext.Projects.Add(new Project
        {
            Id = projectId,
            OwnerId = ownerId,
            ProjectName = "E-Commerce Platform Redesign",
            ProjectType = ProjectType.Web,
            IndustryDomain = "Retail / E-Commerce",
            StartDate = new DateOnly(2025, 2, 1),
            ExpectedEndDate = new DateOnly(2025, 9, 30),
            Status = ProjectStatus.Active
        });

        dbContext.TeamMembers.AddRange(
            CreateTeamMember(projectId, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
            [
                ("Java", ProficiencyLevel.Expert),
                ("Docker", ProficiencyLevel.Advanced)
            ]),
            CreateTeamMember(projectId, "Maya Patel", "Frontend Developer", ExperienceLevel.Mid,
            [
                ("React", ProficiencyLevel.Expert),
                ("TypeScript", ProficiencyLevel.Advanced)
            ]),
            CreateTeamMember(projectId, "No Role", null, ExperienceLevel.Junior,
            [
                ("React", ProficiencyLevel.Intermediate),
                ("TypeScript", ProficiencyLevel.Intermediate)
            ]),
            CreateTeamMember(projectId, "Nadia Shaw", "UI/UX Designer", ExperienceLevel.Lead,
            [
                ("Figma", ProficiencyLevel.Expert)
            ]));

        dbContext.RiskInputData.Add(new RiskInputData
        {
            ProjectId = projectId,
            ProjectType = ProjectType.Web,
            ProjectSize = ProjectSize.Large
        });

        dbContext.SuccessInputData.Add(new SuccessInputData
        {
            ProjectId = projectId,
            ProjectGoalsClarity = 8,
            RequirementsStability = 6,
            TeamCapabilityAlignment = 8,
            ToolTechnologyReadiness = 7,
            QualityBenchmarks = 8
        });

        dbContext.AnalysisResults.AddRange(
            new AnalysisResult
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                AnalysisType = AnalysisType.Team,
                Status = AnalysisStatus.Completed,
                Version = 2,
                ResultData = CreateTeamAnalysisPayload(),
                PartialResponse = false
            },
            new AnalysisResult
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                AnalysisType = AnalysisType.Team,
                Status = AnalysisStatus.Completed,
                Version = 1,
                ResultData = CreateTeamAnalysisPayload(),
                PartialResponse = false
            },
            new AnalysisResult
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                AnalysisType = AnalysisType.Risk,
                Status = AnalysisStatus.Completed,
                Version = 1,
                ResultData = CreateRiskAnalysisPayload(),
                DataSourcesUsed = "{\"teamDataIncluded\":true}",
                PartialResponse = false
            },
            new AnalysisResult
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                AnalysisType = AnalysisType.Success,
                Status = AnalysisStatus.Completed,
                Version = 1,
                ResultData = CreateSuccessPredictionPayload(),
                DataSourcesUsed = "{\"teamData\":true,\"riskData\":true}",
                PartialResponse = false
            });

        dbContext.Reports.AddRange(
            new Report
            {
                ProjectId = projectId,
                ReportType = ReportType.IndividualMember,
                ReportContent = "{}",
                GeneratedAt = new DateTime(2025, 1, 25, 10, 30, 0, DateTimeKind.Utc)
            },
            new Report
            {
                ProjectId = projectId,
                ReportType = ReportType.RiskAnalysis,
                ReportContent = "{}",
                GeneratedAt = new DateTime(2025, 1, 25, 10, 0, 0, DateTimeKind.Utc)
            },
            new Report
            {
                ProjectId = projectId,
                ReportType = ReportType.FullProjectSummary,
                ReportContent = "{}",
                GeneratedAt = new DateTime(2025, 1, 25, 11, 0, 0, DateTimeKind.Utc)
            });

        dbContext.ActivityLogs.AddRange(CreateActivityLogs(projectId));

        await dbContext.SaveChangesAsync();

        return projectId;
    }

    private static TeamMember CreateTeamMember(
        Guid projectId,
        string name,
        string? role,
        ExperienceLevel? experienceLevel,
        IEnumerable<(string SkillName, ProficiencyLevel? ProficiencyLevel)> skills)
    {
        return new TeamMember
        {
            ProjectId = projectId,
            Name = name,
            Role = role,
            ExperienceLevel = experienceLevel,
            Skills = skills.Select(skill => new Skill
            {
                SkillName = skill.SkillName,
                ProficiencyLevel = skill.ProficiencyLevel
            }).ToList()
        };
    }

    private static IEnumerable<ActivityLog> CreateActivityLogs(Guid projectId)
    {
        var timestamps = new[]
        {
            (ActivityType.ReportGenerated, "Report generated: Full Project Summary", new DateTime(2025, 1, 25, 11, 0, 0, DateTimeKind.Utc)),
            (ActivityType.ReportGenerated, "Report generated: Individual Member", new DateTime(2025, 1, 25, 10, 30, 0, DateTimeKind.Utc)),
            (ActivityType.ReportGenerated, "Report generated: Risk Analysis", new DateTime(2025, 1, 25, 10, 0, 0, DateTimeKind.Utc)),
            (ActivityType.PredictionCompleted, "Success prediction completed (v1)", new DateTime(2025, 1, 24, 14, 0, 0, DateTimeKind.Utc)),
            (ActivityType.SuccessDataEntered, "Success prediction data entered", new DateTime(2025, 1, 23, 10, 0, 0, DateTimeKind.Utc)),
            (ActivityType.RiskAnalysisCompleted, "Risk analysis completed (v1)", new DateTime(2025, 1, 22, 14, 0, 0, DateTimeKind.Utc)),
            (ActivityType.TeamAnalysisCompleted, "Team analysis completed (v1)", new DateTime(2025, 1, 21, 10, 0, 0, DateTimeKind.Utc)),
            (ActivityType.RiskDataEntered, "Risk analysis data entered", new DateTime(2025, 1, 20, 10, 30, 0, DateTimeKind.Utc)),
            (ActivityType.NoteAdded, "Follow-up note added for 'Alex Chen'", new DateTime(2025, 1, 20, 10, 0, 0, DateTimeKind.Utc)),
            (ActivityType.IndividualAnalysisCompleted, "Individual analysis completed for 'Alex Chen' (v2)", new DateTime(2025, 1, 19, 14, 0, 0, DateTimeKind.Utc)),
            (ActivityType.ProjectCreated, "Project created", new DateTime(2025, 1, 18, 10, 0, 0, DateTimeKind.Utc))
        };

        return timestamps.Select(item => new ActivityLog
        {
            ProjectId = projectId,
            ActivityType = item.Item1,
            Description = item.Item2,
            Timestamp = item.Item3,
            PerformedBy = Guid.NewGuid()
        });
    }

    private static string CreateTeamAnalysisPayload()
    {
        return """
               {
                 "teamStrengths": [
                   "Strong Java/Spring Boot backend foundation",
                   "Good React/TypeScript frontend coverage",
                   "Balanced experience levels",
                   "Strong product ownership"
                 ],
                 "capabilityGaps": [
                   { "gapName": "DevOps & Infrastructure", "severity": "High" },
                   { "gapName": "Quality Assurance", "severity": "High" },
                   { "gapName": "Security Expertise", "severity": "Medium" },
                   { "gapName": "Data Engineering", "severity": "Low" }
                 ]
               }
               """;
    }

    private static string CreateRiskAnalysisPayload()
    {
        return """
               {
                 "overallRiskHealthScore": 42,
                 "identifiedRisks": [
                   { "riskName": "Legacy System Migration Complexity", "level": "Critical" },
                   { "riskName": "External Dependency Failures", "level": "High" },
                   { "riskName": "DevOps Capability Gap", "level": "High" },
                   { "riskName": "QA Staffing Delays", "level": "Medium" }
                 ]
               }
               """;
    }

    private static string CreateSuccessPredictionPayload()
    {
        return """
               {
                 "successProbability": 72,
                 "confidenceLevel": "Medium",
                 "keySuccessFactors": [
                   { "factor": "Strong stakeholder engagement" },
                   { "factor": "Proven team track record" },
                   { "factor": "Strong technical capability alignment" },
                   { "factor": "Clear roadmap" }
                 ],
                 "keyRiskFactors": [
                   { "factor": "Requirements stability is moderate" },
                   { "factor": "DevOps and infrastructure capability gaps" },
                   { "factor": "High technology complexity" },
                   { "factor": "Vendor dependency risk" }
                 ]
               }
               """;
    }

    private sealed class CountingDashboardService : IDashboardService
    {
        private int _callCount;

        public int CallCount => _callCount;

        public Task<DashboardDto> GetDashboardDataAsync(Guid projectId)
        {
            var callCount = Interlocked.Increment(ref _callCount);

            return Task.FromResult(new DashboardDto
            {
                ProjectOverview = new ProjectOverviewDto
                {
                    ProjectId = projectId,
                    ProjectName = $"Cached Project {callCount}",
                    Status = "Active"
                },
                TeamSummary = new TeamSummaryDto
                {
                    TotalMembers = callCount
                },
                TeamOptimizationStatus = new TeamOptimizationStatusDto(),
                RiskAnalysisStatus = new RiskAnalysisStatusDto(),
                SuccessPredictionStatus = new SuccessPredictionStatusDto(),
                ReportingSummary = new ReportingSummaryDto
                {
                    ReportsByType = new ReportsByTypeDto()
                },
                RecentActivity = []
            });
        }
    }

    private sealed class SlowDashboardService : IDashboardService
    {
        private readonly TimeSpan _delay;
        private int _callCount;

        public SlowDashboardService(TimeSpan delay)
        {
            _delay = delay;
        }

        public int CallCount => _callCount;

        public async Task<DashboardDto> GetDashboardDataAsync(Guid projectId)
        {
            var callCount = Interlocked.Increment(ref _callCount);
            await Task.Delay(_delay);

            return new DashboardDto
            {
                ProjectOverview = new ProjectOverviewDto
                {
                    ProjectId = projectId,
                    ProjectName = $"Slow Project {callCount}",
                    Status = "Active"
                },
                TeamSummary = new TeamSummaryDto
                {
                    TotalMembers = callCount
                },
                TeamOptimizationStatus = new TeamOptimizationStatusDto(),
                RiskAnalysisStatus = new RiskAnalysisStatusDto(),
                SuccessPredictionStatus = new SuccessPredictionStatusDto(),
                ReportingSummary = new ReportingSummaryDto
                {
                    ReportsByType = new ReportsByTypeDto()
                },
                RecentActivity = []
            };
        }
    }
}
