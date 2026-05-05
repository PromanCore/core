using System.Net;
using System.Text.Json.Nodes;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Persistence.Seeders;

namespace ProMan.API.Tests;

public class LiveTeamOptimizationSqlServerTests
{
    private static readonly string[] PreferredGeminiModels =
    [
        "gemini-3.1-flash-lite-preview",
        "gemini-3-flash-preview",
        "gemini-2.5-flash-lite",
        "gemini-2.5-flash"
    ];

    [LiveGeminiFact]
    [Trait("Category", "LiveAI")]
    [Trait("Category", "LiveDatabase")]
    public async Task GeminiProvider_ShouldPersist_Member_And_Team_AnalysisResults_ToSqlServer()
    {
        var apiKey = LiveIntegrationSettings.ResolveGeminiApiKey()!;
        var model = LiveIntegrationSettings.ResolveGeminiModel();
        var connectionString = LiveIntegrationSettings.ResolveSqlServerConnectionString()
            ?? throw new InvalidOperationException("SQL Server connection string is not configured.");
        var configuredModels = BuildGeminiModelPreference(model);

        await using var factory = new TestApplicationFactory(
            configurationOverrides: BuildGeminiConfiguration(connectionString, apiKey, configuredModels),
            useInMemoryDatabase: false);

        await SeedPromptTemplatesAsync(factory);

        var client = factory.CreateClient();
        var session = await EnsureUserSessionAsync(client, "sarah.johnson@example.com", "SecureP@ss123", "Sarah Johnson");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(
            factory,
            project.Id,
            "Alex Chen",
            "Backend Engineer",
            ExperienceLevel.Senior,
            [("C#", ProficiencyLevel.Expert), ("ASP.NET Core", ProficiencyLevel.Advanced), ("SQL Server", ProficiencyLevel.Advanced)]);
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
            [("Docker", ProficiencyLevel.Advanced), ("Kubernetes", ProficiencyLevel.Intermediate), ("Azure DevOps", ProficiencyLevel.Advanced)]);
        await SeedMemberNoteAsync(
            factory,
            member.Id,
            "Recent impact",
            "Improved API latency and consistently unblocks release work.");

        var individualResponse = await PostWithRateLimitRetriesAsync(
            authorizedClient,
            $"/api/projects/{project.Id}/members/{member.Id}/analyze");

        individualResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var individualJson = await AuthTestHelpers.ReadJsonAsync(individualResponse);
        individualJson["data"]!["analysisType"]!.GetValue<string>().Should().Be("Individual");
        individualJson["data"]!["memberId"]!.GetValue<string>().Should().Be(member.Id.ToString());
        individualJson["data"]!["summary"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();

        var teamResponse = await PostWithRateLimitRetriesAsync(
            authorizedClient,
            $"/api/projects/{project.Id}/team/analyze");

        teamResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var teamJson = await AuthTestHelpers.ReadJsonAsync(teamResponse);
        teamJson["data"]!["analysisType"]!.GetValue<string>().Should().Be("Team");
        teamJson["data"]!["summary"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var analysisResults = await dbContext.AnalysisResults
            .Where(result => result.ProjectId == project.Id)
            .OrderBy(result => result.CreatedAt)
            .ToListAsync();

        analysisResults.Should().ContainSingle(result =>
            result.MemberId == member.Id
            && result.AnalysisType == AnalysisType.Individual
            && result.Status == AnalysisStatus.Completed
            && result.Version == 1
            && !string.IsNullOrWhiteSpace(result.ResultData)
            && !string.IsNullOrWhiteSpace(result.DataSourcesUsed));

        analysisResults.Should().ContainSingle(result =>
            result.MemberId == null
            && result.AnalysisType == AnalysisType.Team
            && result.Status == AnalysisStatus.Completed
            && result.Version == 1
            && !string.IsNullOrWhiteSpace(result.ResultData)
            && !string.IsNullOrWhiteSpace(result.DataSourcesUsed));

        var individualResult = analysisResults.Single(result => result.AnalysisType == AnalysisType.Individual);
        var teamResult = analysisResults.Single(result => result.AnalysisType == AnalysisType.Team);

        JsonNode.Parse(individualResult.ResultData)!["Summary"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        JsonNode.Parse(teamResult.ResultData)!["Summary"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        individualResult.DataSourcesUsed.Should().Contain("provider:gemini");
        teamResult.DataSourcesUsed.Should().Contain("provider:gemini");
        configuredModels.Should().Contain(modelName => individualResult.DataSourcesUsed!.Contains($"model:{modelName}", StringComparison.OrdinalIgnoreCase));
        configuredModels.Should().Contain(modelName => teamResult.DataSourcesUsed!.Contains($"model:{modelName}", StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<string> BuildGeminiModelPreference(string preferredModel)
    {
        return PreferredGeminiModels
            .Prepend(preferredModel)
            .Where(model => !string.IsNullOrWhiteSpace(model))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static Dictionary<string, string?> BuildGeminiConfiguration(
        string connectionString,
        string apiKey,
        IReadOnlyList<string> configuredModels)
    {
        var configuration = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString,
            ["AISettings:Provider"] = "Gemini",
            ["AISettings:ApiKey"] = apiKey,
            ["AISettings:Model"] = configuredModels[0],
            ["AISettings:MaxRetries"] = "3",
            ["AISettings:TimeoutSeconds"] = "60",
            ["AISettings:RetryTimeoutSeconds"] = "90"
        };

        for (var index = 0; index < configuredModels.Count; index++)
            configuration[$"AISettings:Models:{index}"] = configuredModels[index];

        return configuration;
    }

    private static async Task<AuthSession> EnsureUserSessionAsync(
        HttpClient client,
        string email,
        string password,
        string fullName)
    {
        var loginResponse = await client.PostAsync("/api/auth/login", AuthTestHelpers.CreateJsonContent(new
        {
            email,
            password
        }));

        if (loginResponse.StatusCode == HttpStatusCode.OK)
        {
            var json = await AuthTestHelpers.ReadJsonAsync(loginResponse);
            return new AuthSession(
                json["data"]!["accessToken"]!.GetValue<string>(),
                json["data"]!["refreshToken"]!.GetValue<string>(),
                Guid.Parse(json["data"]!["user"]!["id"]!.GetValue<string>()),
                json["data"]!["user"]!["email"]!.GetValue<string>());
        }

        var registerResponse = await client.PostAsync("/api/auth/register", AuthTestHelpers.CreateJsonContent(new
        {
            fullName,
            email,
            password,
            confirmPassword = password
        }));

        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        return await AuthTestHelpers.LoginAsync(client, email, password);
    }

    private static async Task<HttpResponseMessage> PostWithRateLimitRetriesAsync(
        HttpClient client,
        string requestUri,
        int maxRateLimitRetries = 2)
    {
        HttpResponseMessage? response = null;

        for (var attempt = 0; attempt <= maxRateLimitRetries; attempt++)
        {
            response = await client.PostAsync(requestUri, null);
            if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt == maxRateLimitRetries)
                return response;

            var retryDelay = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(30 * (attempt + 1));
            response.Dispose();
            await Task.Delay(retryDelay);
        }

        throw new InvalidOperationException("Rate-limited request retry loop exited unexpectedly.");
    }

    private static async Task SeedPromptTemplatesAsync(TestApplicationFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }

    private static async Task<Project> SeedProjectAsync(TestApplicationFactory factory, Guid ownerId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = $"Team Optimization Validation {Guid.NewGuid():N}".Substring(0, 36),
            ProjectType = ProjectType.Web,
            IndustryDomain = "Operations",
            Description = "Validate live member and team optimization analysis persistence in SQL Server.",
            StartDate = new DateOnly(2026, 4, 24),
            ExpectedEndDate = new DateOnly(2026, 10, 30),
            Status = ProjectStatus.Active
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task<TeamMember> SeedTeamMemberAsync(
        TestApplicationFactory factory,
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
        TestApplicationFactory factory,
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
}
