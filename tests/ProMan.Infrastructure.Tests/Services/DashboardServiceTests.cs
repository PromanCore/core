using System.Diagnostics;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Services;

namespace ProMan.Infrastructure.Tests.Services;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetDashboardDataAsync_ShouldAggregateFullyPopulatedProject()
    {
        var (serviceProvider, projectId) = await CreateDashboardScenarioAsync();
        var service = new DashboardService(serviceProvider.GetRequiredService<IServiceScopeFactory>());

        var dashboard = await service.GetDashboardDataAsync(projectId);

        dashboard.ProjectOverview.ProjectId.Should().Be(projectId);
        dashboard.ProjectOverview.ProjectName.Should().Be("E-Commerce Platform Redesign");
        dashboard.ProjectOverview.Status.Should().Be("Active");
        dashboard.TeamSummary.TotalMembers.Should().Be(4);
        dashboard.TeamSummary.RoleDistribution.Should().Contain(item => item.Role == "Unassigned" && item.Count == 1);
        dashboard.TeamSummary.ExperienceLevelDistribution.Should().Contain(item => item.Level == "Lead" && item.Count == 1);
        dashboard.TeamSummary.TopSkills[0].SkillName.Should().Be("React");
        dashboard.TeamSummary.TopSkills[0].MemberCount.Should().Be(2);

        dashboard.TeamOptimizationStatus.Status.Should().Be("completed");
        dashboard.TeamOptimizationStatus.TotalAnalysesPerformed.Should().Be(2);
        dashboard.TeamOptimizationStatus.LatestAnalysisVersion.Should().Be(2);
        dashboard.TeamOptimizationStatus.LatestCompletedAnalysisId.Should().NotBeEmpty();
        dashboard.TeamOptimizationStatus.LatestTeamHighlights.Should().NotBeNull();
        dashboard.TeamOptimizationStatus.LatestTeamHighlights!.TeamStrengths.Should().HaveCount(3);
        dashboard.TeamOptimizationStatus.LatestTeamHighlights.TopGaps.Should().ContainInOrder(
            "DevOps & Infrastructure",
            "Quality Assurance",
            "Security Expertise");

        dashboard.RiskAnalysisStatus.Status.Should().Be("completed");
        dashboard.RiskAnalysisStatus.RiskDataEntered.Should().BeTrue();
        dashboard.RiskAnalysisStatus.TotalAnalysesPerformed.Should().Be(1);
        dashboard.RiskAnalysisStatus.LatestRiskHighlights.Should().NotBeNull();
        dashboard.RiskAnalysisStatus.LatestRiskHighlights!.RiskHealthScore.Should().Be(42);
        dashboard.RiskAnalysisStatus.LatestRiskHighlights.TotalRisksIdentified.Should().Be(4);
        dashboard.RiskAnalysisStatus.LatestRiskHighlights.RisksByLevel.Critical.Should().Be(1);
        dashboard.RiskAnalysisStatus.LatestRiskHighlights.TopRisks.Select(risk => risk.Name).Should().ContainInOrder(
            "Legacy System Migration Complexity",
            "External Dependency Failures",
            "DevOps Capability Gap");

        dashboard.SuccessPredictionStatus.Status.Should().Be("completed");
        dashboard.SuccessPredictionStatus.SuccessDataEntered.Should().BeTrue();
        dashboard.SuccessPredictionStatus.TotalPredictionsPerformed.Should().Be(1);
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights.Should().NotBeNull();
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights!.SuccessProbability.Should().Be(72);
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights.ConfidenceLevel.Should().Be("Medium");
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights.TopSuccessFactors.Should().HaveCount(3);
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights.DataSourcesUsed.TeamData.Should().BeTrue();
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights.DataSourcesUsed.RiskData.Should().BeTrue();

        dashboard.ReportingSummary.TotalReportsGenerated.Should().Be(3);
        dashboard.ReportingSummary.ReportsByType.IndividualMember.Should().Be(1);
        dashboard.ReportingSummary.ReportsByType.RiskAnalysis.Should().Be(1);
        dashboard.ReportingSummary.ReportsByType.FullProjectSummary.Should().Be(1);
        dashboard.ReportingSummary.LatestReportDate.Should().NotBeNull();

        dashboard.RecentActivity.Should().HaveCount(10);
        dashboard.RecentActivity[0].ActivityType.Should().Be("report_generated");
        dashboard.RecentActivity[0].Description.Should().Be("Report generated: Full Project Summary");
        dashboard.RecentActivity[9].ActivityType.Should().Be("individual_analysis_completed");
    }

    [Fact]
    public async Task GetDashboardDataAsync_ShouldReturnEmptySectionsForBrandNewProject()
    {
        var databaseRoot = new InMemoryDatabaseRoot();
        var services = new ServiceCollection();
        var databaseName = $"dashboard-empty-{Guid.NewGuid():N}";
        services.AddScoped(_ => CreateDbContext(databaseName, databaseRoot));

        await using var serviceProvider = services.BuildServiceProvider();

        var projectId = Guid.NewGuid();
        await using (var scope = serviceProvider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Projects.Add(new Project
            {
                Id = projectId,
                OwnerId = Guid.NewGuid(),
                ProjectName = "New Project",
                Status = ProjectStatus.Active
            });
            await dbContext.SaveChangesAsync();
        }

        var service = new DashboardService(serviceProvider.GetRequiredService<IServiceScopeFactory>());

        var dashboard = await service.GetDashboardDataAsync(projectId);

        dashboard.ProjectOverview.ProjectId.Should().Be(projectId);
        dashboard.TeamSummary.TotalMembers.Should().Be(0);
        dashboard.TeamSummary.RoleDistribution.Should().BeEmpty();
        dashboard.TeamSummary.ExperienceLevelDistribution.Should().BeEmpty();
        dashboard.TeamSummary.TopSkills.Should().BeEmpty();
        dashboard.TeamOptimizationStatus.Status.Should().Be("not_started");
        dashboard.TeamOptimizationStatus.LatestCompletedAnalysisId.Should().BeNull();
        dashboard.TeamOptimizationStatus.LatestTeamHighlights.Should().BeNull();
        dashboard.RiskAnalysisStatus.Status.Should().Be("not_started");
        dashboard.RiskAnalysisStatus.RiskDataEntered.Should().BeFalse();
        dashboard.RiskAnalysisStatus.LatestRiskHighlights.Should().BeNull();
        dashboard.SuccessPredictionStatus.Status.Should().Be("not_started");
        dashboard.SuccessPredictionStatus.SuccessDataEntered.Should().BeFalse();
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights.Should().BeNull();
        dashboard.ReportingSummary.TotalReportsGenerated.Should().Be(0);
        dashboard.RecentActivity.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDashboardDataAsync_ShouldCompleteWithinTwoSeconds_ForTypicalProject()
    {
        var (serviceProvider, projectId) = await CreateDashboardScenarioAsync();
        var service = new DashboardService(serviceProvider.GetRequiredService<IServiceScopeFactory>());

        var stopwatch = Stopwatch.StartNew();
        var dashboard = await service.GetDashboardDataAsync(projectId);
        stopwatch.Stop();

        dashboard.ProjectOverview.ProjectId.Should().Be(projectId);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task GetDashboardDataAsync_ShouldDetermineInProgressAndFailedStatusesCorrectly()
    {
        var databaseRoot = new InMemoryDatabaseRoot();
        var services = new ServiceCollection();
        var databaseName = $"dashboard-statuses-{Guid.NewGuid():N}";
        services.AddScoped(_ => CreateDbContext(databaseName, databaseRoot));

        await using var serviceProvider = services.BuildServiceProvider();
        var projectId = Guid.NewGuid();

        await using (var scope = serviceProvider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Projects.Add(new Project
            {
                Id = projectId,
                OwnerId = Guid.NewGuid(),
                ProjectName = "Status Matrix Project",
                Status = ProjectStatus.Active
            });

            dbContext.TeamMembers.Add(CreateTeamMember(projectId, "Alex", "Backend Developer", ExperienceLevel.Mid,
            [
                ("C#", ProficiencyLevel.Advanced)
            ]));

            dbContext.RiskInputData.Add(new RiskInputData
            {
                ProjectId = projectId,
                ProjectSize = ProjectSize.Medium
            });

            dbContext.SuccessInputData.Add(new SuccessInputData
            {
                ProjectId = projectId,
                ProjectGoalsClarity = 7,
                RequirementsStability = 6
            });

            dbContext.AnalysisResults.AddRange(
                new AnalysisResult
                {
                    Id = Guid.NewGuid(),
                    ProjectId = projectId,
                    AnalysisType = AnalysisType.Team,
                    Status = AnalysisStatus.Completed,
                    Version = 1,
                    ResultData = CreateTeamAnalysisPayload()
                },
                new AnalysisResult
                {
                    Id = Guid.NewGuid(),
                    ProjectId = projectId,
                    AnalysisType = AnalysisType.Team,
                    Status = AnalysisStatus.InProgress,
                    Version = 2,
                    ResultData = "{}"
                },
                new AnalysisResult
                {
                    Id = Guid.NewGuid(),
                    ProjectId = projectId,
                    AnalysisType = AnalysisType.Risk,
                    Status = AnalysisStatus.Completed,
                    Version = 1,
                    ResultData = CreateRiskAnalysisPayload()
                },
                new AnalysisResult
                {
                    Id = Guid.NewGuid(),
                    ProjectId = projectId,
                    AnalysisType = AnalysisType.Risk,
                    Status = AnalysisStatus.Failed,
                    Version = 2,
                    ResultData = string.Empty
                },
                new AnalysisResult
                {
                    Id = Guid.NewGuid(),
                    ProjectId = projectId,
                    AnalysisType = AnalysisType.Success,
                    Status = AnalysisStatus.InProgress,
                    Version = 1,
                    ResultData = "{}"
                });

            await dbContext.SaveChangesAsync();
        }

        var service = new DashboardService(serviceProvider.GetRequiredService<IServiceScopeFactory>());

        var dashboard = await service.GetDashboardDataAsync(projectId);

        dashboard.TeamOptimizationStatus.Status.Should().Be("in_progress");
        dashboard.TeamOptimizationStatus.LatestAnalysisVersion.Should().Be(2);
        dashboard.TeamOptimizationStatus.LatestCompletedAnalysisId.Should().NotBeEmpty();
        dashboard.TeamOptimizationStatus.TotalAnalysesPerformed.Should().Be(2);
        dashboard.TeamOptimizationStatus.LatestTeamHighlights.Should().BeNull();

        dashboard.RiskAnalysisStatus.Status.Should().Be("failed");
        dashboard.RiskAnalysisStatus.LatestAnalysisVersion.Should().Be(2);
        dashboard.RiskAnalysisStatus.TotalAnalysesPerformed.Should().Be(2);
        dashboard.RiskAnalysisStatus.LatestRiskHighlights.Should().BeNull();

        dashboard.SuccessPredictionStatus.Status.Should().Be("in_progress");
        dashboard.SuccessPredictionStatus.LatestPredictionVersion.Should().Be(1);
        dashboard.SuccessPredictionStatus.TotalPredictionsPerformed.Should().Be(1);
        dashboard.SuccessPredictionStatus.LatestPredictionHighlights.Should().BeNull();
    }

    private static async Task<(ServiceProvider ServiceProvider, Guid ProjectId)> CreateDashboardScenarioAsync()
    {
        var databaseRoot = new InMemoryDatabaseRoot();
        var services = new ServiceCollection();
        var databaseName = $"dashboard-service-{Guid.NewGuid():N}";
        services.AddScoped(_ => CreateDbContext(databaseName, databaseRoot));

        var serviceProvider = services.BuildServiceProvider();
        var projectId = Guid.NewGuid();

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        dbContext.Projects.Add(new Project
        {
            Id = projectId,
            OwnerId = Guid.NewGuid(),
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

        return (serviceProvider, projectId);
    }

    private static ApplicationDbContext CreateDbContext(string databaseName, InMemoryDatabaseRoot databaseRoot)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName, databaseRoot)
            .Options;

        return new ApplicationDbContext(options);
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
}
