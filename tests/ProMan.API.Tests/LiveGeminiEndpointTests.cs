using System.Net;
using System.Text.Json.Nodes;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Persistence.Seeders;

namespace ProMan.API.Tests;

public sealed class LiveGeminiFactAttribute : FactAttribute
{
    public LiveGeminiFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(LiveIntegrationSettings.ResolveGeminiApiKey()))
            Skip = "Set PROMAN_GEMINI_API_KEY, GEMINI_API_KEY, or GOOGLE_API_KEY to run live Gemini tests.";
    }
}

public class LiveGeminiEndpointTests
{
    [LiveGeminiFact]
    [Trait("Category", "LiveAI")]
    public async Task GeminiProvider_ShouldHandle_AllAiEndpoints_EndToEnd()
    {
        var apiKey = LiveIntegrationSettings.ResolveGeminiApiKey()!;
        var model = LiveIntegrationSettings.ResolveGeminiModel();

        await using var factory = new TestApplicationFactory(configurationOverrides: new Dictionary<string, string?>
        {
            ["AISettings:Provider"] = "Gemini",
            ["AISettings:ApiKey"] = apiKey,
            ["AISettings:Model"] = model,
            ["AISettings:MaxRetries"] = "2",
            ["AISettings:TimeoutSeconds"] = "60",
            ["AISettings:RetryTimeoutSeconds"] = "90"
        });

        await SeedPromptTemplatesAsync(factory);

        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(
            client,
            $"live-gemini-{Guid.NewGuid():N}@example.com",
            fullName: "Gemini Integration");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId);
        var primaryMember = await SeedTeamMemberAsync(
            factory,
            project.Id,
            "Alex Chen",
            "Backend Engineer",
            ExperienceLevel.Senior,
            [("C#", ProficiencyLevel.Expert), ("ASP.NET Core", ProficiencyLevel.Expert), ("PostgreSQL", ProficiencyLevel.Advanced)]);
        await SeedTeamMemberAsync(
            factory,
            project.Id,
            "Maya Patel",
            "Frontend Engineer",
            ExperienceLevel.Mid,
            [("React", ProficiencyLevel.Expert), ("TypeScript", ProficiencyLevel.Advanced), ("Playwright", ProficiencyLevel.Intermediate)]);
        await SeedTeamMemberAsync(
            factory,
            project.Id,
            "Omar Hassan",
            "DevOps Engineer",
            ExperienceLevel.Mid,
            [("Docker", ProficiencyLevel.Advanced), ("Kubernetes", ProficiencyLevel.Intermediate), ("GitHub Actions", ProficiencyLevel.Advanced)]);
        await SeedMemberNoteAsync(
            factory,
            primaryMember.Id,
            "Ownership",
            "Consistently unblocks the team and makes sound architecture tradeoffs.");
        await SeedMemberNoteAsync(
            factory,
            primaryMember.Id,
            "Growth area",
            "Could delegate more operational work to reduce bottlenecks during release weeks.");
        await SeedRiskInputDataAsync(factory, project.Id);
        await SeedSuccessInputDataAsync(factory, project.Id);

        var individualResponse = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members/{primaryMember.Id}/analyze",
            null);

        individualResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var individualJson = await AuthTestHelpers.ReadJsonAsync(individualResponse);
        individualJson["data"]!["analysisType"]!.GetValue<string>().Should().Be("Individual");
        individualJson["data"]!["memberId"]!.GetValue<string>().Should().Be(primaryMember.Id.ToString());
        individualJson["data"]!["memberName"]!.GetValue<string>().Should().Be("Alex Chen");
        individualJson["data"]!["skillsAdequacyAssessment"]!["overallScore"]!.GetValue<int>().Should().BeInRange(0, 100);
        individualJson["data"]!["roleFitEvaluation"]!["fitLevel"]!.GetValue<string>()
            .Should().BeOneOf("PoorFit", "PartialFit", "GoodFit", "ExcellentFit");
        individualJson["data"]!["performancePotential"]!["potentialLevel"]!.GetValue<string>()
            .Should().BeOneOf("Low", "Moderate", "High", "Exceptional");
        individualJson["data"]!["developmentRecommendations"]!.AsArray().Count.Should().BeGreaterThan(0);
        individualJson["data"]!["summary"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();

        var teamResponse = await authorizedClient.PostAsync($"/api/projects/{project.Id}/team/analyze", null);

        teamResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var teamJson = await AuthTestHelpers.ReadJsonAsync(teamResponse);
        teamJson["data"]!["analysisType"]!.GetValue<string>().Should().Be("Team");
        teamJson["data"]!["teamCompositionBalance"]!["overallScore"]!.GetValue<int>().Should().BeInRange(0, 100);
        teamJson["data"]!["skillCoverageAnalysis"]!["coverageScore"]!.GetValue<int>().Should().BeInRange(0, 100);
        teamJson["data"]!["capabilityGaps"]!.AsArray().Count.Should().BeGreaterThan(0);
        teamJson["data"]!["teamStrengths"]!.AsArray().Count.Should().BeGreaterThan(0);
        teamJson["data"]!["optimizationRecommendations"]!.AsArray().Count.Should().BeGreaterThan(0);
        teamJson["data"]!["summary"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();

        var teamHistoryResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses");

        teamHistoryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var teamHistoryJson = await AuthTestHelpers.ReadJsonAsync(teamHistoryResponse);
        teamHistoryJson["meta"]!["totalCount"]!.GetValue<int>().Should().Be(2);
        teamHistoryJson["data"]!.AsArray()
            .Select(item => item!["analysisType"]!.GetValue<string>())
            .Should()
            .Contain(["Individual", "Team"]);

        var riskResponse = await authorizedClient.PostAsync($"/api/projects/{project.Id}/risk/analyze", null);

        riskResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var riskJson = await AuthTestHelpers.ReadJsonAsync(riskResponse);
        var riskAnalysisId = riskJson["data"]!["analysisId"]!.GetValue<string>();
        riskJson["data"]!["overallRiskHealthScore"]!.GetValue<int>().Should().BeInRange(0, 100);
        riskJson["data"]!["identifiedRisks"]!.AsArray().Count.Should().BeGreaterThan(0);
        riskJson["data"]!["predictiveWarnings"]!.AsArray().Count.Should().BeGreaterThan(0);
        riskJson["data"]!["summaryAndRecommendations"]!["actionableRecommendations"]!.AsArray().Count.Should().BeGreaterThan(0);
        riskJson["data"]!["dataSourcesUsed"]!["teamDataIncluded"]!.GetValue<bool>().Should().BeTrue();

        var riskResultResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/results");

        riskResultResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var riskResultJson = await AuthTestHelpers.ReadJsonAsync(riskResultResponse);
        riskResultJson["data"]!["analysisId"]!.GetValue<string>().Should().Be(riskAnalysisId);
        riskResultJson["data"]!["identifiedRisks"]!.AsArray().Count.Should().BeGreaterThan(0);

        var riskHistoryResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/analyses");

        riskHistoryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var riskHistoryJson = await AuthTestHelpers.ReadJsonAsync(riskHistoryResponse);
        riskHistoryJson["meta"]!["totalCount"]!.GetValue<int>().Should().Be(1);
        riskHistoryJson["data"]![0]!["analysisId"]!.GetValue<string>().Should().Be(riskAnalysisId);
        riskHistoryJson["data"]![0]!["riskHealthScore"]!.GetValue<int>().Should().BeInRange(0, 100);

        var successResponse = await authorizedClient.PostAsync($"/api/projects/{project.Id}/success/predict", null);

        successResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var successJson = await AuthTestHelpers.ReadJsonAsync(successResponse);
        var predictionId = successJson["data"]!["predictionId"]!.GetValue<string>();
        successJson["data"]!["successProbability"]!.GetValue<int>().Should().BeInRange(0, 100);
        successJson["data"]!["confidenceLevel"]!.GetValue<string>().Should().BeOneOf("Low", "Medium", "High");
        successJson["data"]!["keySuccessFactors"]!.AsArray().Count.Should().BeGreaterThan(0);
        successJson["data"]!["keyRiskFactors"]!.AsArray().Count.Should().BeGreaterThan(0);
        successJson["data"]!["improvementRecommendations"]!.AsArray().Count.Should().BeGreaterThan(0);
        successJson["data"]!["dataSourcesUsed"]!["teamData"]!.GetValue<bool>().Should().BeTrue();
        successJson["data"]!["dataSourcesUsed"]!["riskData"]!.GetValue<bool>().Should().BeTrue();

        var successResultResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/results");

        successResultResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var successResultJson = await AuthTestHelpers.ReadJsonAsync(successResultResponse);
        successResultJson["data"]!["predictionId"]!.GetValue<string>().Should().Be(predictionId);
        successResultJson["data"]!["successProbability"]!.GetValue<int>().Should().BeInRange(0, 100);

        var successHistoryResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/predictions");

        successHistoryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var successHistoryJson = await AuthTestHelpers.ReadJsonAsync(successHistoryResponse);
        successHistoryJson["meta"]!["totalCount"]!.GetValue<int>().Should().Be(1);
        successHistoryJson["data"]![0]!["predictionId"]!.GetValue<string>().Should().Be(predictionId);
        successHistoryJson["data"]![0]!["successProbability"]!.GetValue<int>().Should().BeInRange(0, 100);
    }

    private static async Task SeedPromptTemplatesAsync(TestApplicationFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }

    private static async Task<Project> SeedProjectAsync(
        WebApplicationFactory<Program> factory,
        Guid ownerId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = "Warehouse Operations Control Platform",
            ProjectType = ProjectType.Web,
            IndustryDomain = "Logistics",
            Description = "Build a web platform that coordinates warehouse workflows, dispatch updates, and exception handling.",
            StartDate = new DateOnly(2026, 4, 1),
            ExpectedEndDate = new DateOnly(2026, 11, 30),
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
        string role,
        ExperienceLevel experienceLevel,
        IEnumerable<(string SkillName, ProficiencyLevel ProficiencyLevel)> skills)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var member = new TeamMember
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

        dbContext.TeamMembers.Add(member);

        var project = await dbContext.Projects.FirstAsync(current => current.Id == projectId);
        project.TeamMemberCount++;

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
            IndustryDomain = "Logistics",
            BudgetRange = BudgetRange.From200KTo500K,
            TimelineDuration = TimelineDuration.From6To12Months,
            ResourceAvailability = ResourceAvailability.Adequate,
            TeamExperienceLevel = TeamExperienceLevel.Mixed,
            TechnologyComplexity = TechnologyComplexity.High,
            ExternalDependenciesCount = 4,
            ExternalDependenciesDescription = "ERP integration, barcode device vendor, SMS gateway, and reporting warehouse.",
            AdditionalContext = "The rollout has a fixed go-live window before peak seasonal demand."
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
            ToolTechnologyReadiness = 8,
            RiskMitigationPlanning = RiskMitigationPlanning.Moderate,
            HistoricalPerformance = HistoricalPerformance.Good,
            QualityBenchmarks = 8,
            AdditionalContext = "Leadership is highly engaged and there is clear operational urgency for a successful launch.",
            ExpectedKPIs =
            [
                new ExpectedKPI
                {
                    KpiName = "Order Processing Time",
                    TargetValue = "< 3 minutes",
                    Unit = "minutes"
                },
                new ExpectedKPI
                {
                    KpiName = "Dispatch Accuracy",
                    TargetValue = "> 99.5%",
                    Unit = "percent"
                }
            ]
        });

        await dbContext.SaveChangesAsync();
    }
}

internal static class LiveIntegrationSettings
{
    private static readonly Lazy<IConfigurationRoot> Configuration = new(BuildConfiguration);

    public static string? ResolveGeminiApiKey()
    {
        return Environment.GetEnvironmentVariable("PROMAN_GEMINI_API_KEY")
               ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
               ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY")
               ?? Configuration.Value["AISettings:ApiKey"];
    }

    public static string ResolveGeminiModel()
    {
        return Environment.GetEnvironmentVariable("PROMAN_GEMINI_LIVE_MODEL")
               ?? Environment.GetEnvironmentVariable("PROMAN_GEMINI_MODEL")
               ?? "gemini-3.1-flash-lite-preview";
    }

    public static string? ResolveSqlServerConnectionString()
    {
        return Environment.GetEnvironmentVariable("PROMAN_SQLSERVER_CONNECTION_STRING")
               ?? Configuration.Value.GetConnectionString("DefaultConnection");
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var apiProjectPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/ProMan.API"));

        return new ConfigurationBuilder()
            .SetBasePath(apiProjectPath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();
    }
}
