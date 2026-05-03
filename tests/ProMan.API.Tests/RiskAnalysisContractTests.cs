using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class RiskAnalysisContractTests
{
    [Fact]
    public async Task RequestRiskAnalysis_ShouldMatchContract_StoreResult_AndCapturePrompt()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => Task.FromResult(new AIApiResponse
            {
                RawResponse = CreateRiskAnalysisPayload(
                    overallRiskHealthScore: 42,
                    riskCount: 2,
                    teamDataIncluded: true)
            })
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-analysis@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(
            factory,
            session.UserId,
            "E-Commerce Platform Redesign",
            ProjectType.Web,
            "Retail / E-Commerce",
            "Platform overhaul",
            new DateOnly(2025, 1, 20),
            new DateOnly(2025, 9, 30));
        await SeedRiskInputDataAsync(factory, project.Id);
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
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/risk/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisId"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["identifiedRisks"]!.AsArray().Count.Should().Be(2);
        json["data"]!["identifiedRisks"]![0]!["riskName"]!.GetValue<string>().Should().Be("Risk 1");
        json["data"]!["overallRiskHealthScore"]!.GetValue<int>().Should().Be(42);
        json["data"]!["predictiveWarnings"]!.AsArray().Count.Should().Be(1);
        json["data"]!["summaryAndRecommendations"]!["summary"]!.GetValue<string>().Should().Contain("42/100");
        json["data"]!["summaryAndRecommendations"]!["actionableRecommendations"]!.AsArray().Count.Should().Be(1);
        json["data"]!["dataSourcesUsed"]!["teamDataIncluded"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["version"]!.GetValue<int>().Should().Be(1);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeFalse();
        json["meta"]!.AsObject().Count.Should().Be(0);

        fakeAiClient.Requests.Should().ContainSingle();
        fakeAiClient.Requests[0].Prompt.Should().Contain("E-Commerce Platform Redesign");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Retail / E-Commerce");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Platform overhaul");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Backend Developer");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Frontend Developer");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Java");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.AnalysisType == AnalysisType.Risk
            && result.Status == AnalysisStatus.Completed
            && result.Version == 1
            && result.DataSourcesUsed!.Contains("\"teamDataIncluded\":true"));
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.RiskAnalysisCompleted);

        var historyResponse = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/analyses");
        historyResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var historyJson = await AuthTestHelpers.ReadJsonAsync(historyResponse);
        historyJson["data"]![0]!["riskHealthScore"]!.GetValue<int>().Should().Be(42);
        historyJson["data"]![0]!["totalRisksIdentified"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task RequestRiskAnalysis_WhenNoRiskDataExists_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-analysis-missing-data@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/risk/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Please enter risk analysis data before requesting analysis");
    }

    [Fact]
    public async Task RequestRiskAnalysis_WhenRiskDataIsInsufficient_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-analysis-not-ready@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedRiskInputDataAsync(factory, project.Id, readyForAnalysis: false);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/risk/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Insufficient data for risk analysis. Please provide at least project size and two constraint or operational factor fields");
    }

    [Fact]
    public async Task RequestRiskAnalysis_WhenAnalysisAlreadyInProgress_ShouldReturnConflict()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-analysis-conflict@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedRiskInputDataAsync(factory, project.Id);
        await SeedPromptTemplatesAsync(factory);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisStatus.InProgress, 1, "{}", null);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/risk/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("A risk analysis is already in progress for this project. Please wait for it to complete");
    }

    [Fact]
    public async Task RequestRiskAnalysis_WhenAiFails_ShouldMarkAnalysisFailed()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => throw new ProMan.Application.Common.Exceptions.AIInvalidResponseException()
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-analysis-failure@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedRiskInputDataAsync(factory, project.Id);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/risk/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.AnalysisType == AnalysisType.Risk
            && result.Status == AnalysisStatus.Failed);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.RiskAnalysisFailed);
    }

    [Fact]
    public async Task RequestRiskAnalysis_WhenNoTeamMembersExist_ShouldPersistTeamDataIncludedFalse()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => Task.FromResult(new AIApiResponse
            {
                RawResponse = CreateRiskAnalysisPayload(
                    overallRiskHealthScore: 58,
                    riskCount: 1,
                    teamDataIncluded: false)
            })
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-analysis-no-team@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedRiskInputDataAsync(factory, project.Id);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/risk/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["dataSourcesUsed"]!["teamDataIncluded"]!.GetValue<bool>().Should().BeFalse();
    }

    [Fact]
    public async Task GetRiskAnalysisResult_WithoutAnalysisId_ShouldReturnLatestCompletedAnalysis()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-results-latest@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var first = await SeedAnalysisResultAsync(factory, project.Id, AnalysisStatus.Completed, 1, CreateRiskAnalysisPayload(42, 2, true), "{\"teamDataIncluded\":true}");
        var second = await SeedAnalysisResultAsync(factory, project.Id, AnalysisStatus.Completed, 2, CreateRiskAnalysisPayload(61, 3, false), "{\"teamDataIncluded\":false}");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/results");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisId"]!.GetValue<string>().Should().Be(second.Id.ToString());
        json["data"]!["overallRiskHealthScore"]!.GetValue<int>().Should().Be(61);
        json["data"]!["version"]!.GetValue<int>().Should().Be(2);
        json["data"]!["dataSourcesUsed"]!["teamDataIncluded"]!.GetValue<bool>().Should().BeFalse();
        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public async Task GetRiskAnalysisResult_WithSpecificAnalysisId_ShouldReturnRequestedAnalysis()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-results-specific@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var analysis = await SeedAnalysisResultAsync(factory, project.Id, AnalysisStatus.Completed, 3, CreateRiskAnalysisPayload(49, 4, true), "{\"teamDataIncluded\":true}");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/results?analysisId={analysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisId"]!.GetValue<string>().Should().Be(analysis.Id.ToString());
        json["data"]!["overallRiskHealthScore"]!.GetValue<int>().Should().Be(49);
        json["data"]!["version"]!.GetValue<int>().Should().Be(3);
    }

    [Fact]
    public async Task GetRiskAnalysisResult_WithUnknownAnalysisId_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-results-missing@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/results?analysisId={Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Risk analysis not found");
    }

    [Fact]
    public async Task GetRiskAnalysisResult_WhenNoCompletedAnalysisExists_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-results-none@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/results");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("No risk analysis results found for this project");
    }

    [Fact]
    public async Task GetRiskAnalysisResult_WithSpecificAnalysisFromAnotherProject_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var firstSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-results-owner-a@example.com");
        var secondSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-results-owner-b@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, firstSession.AccessToken);
        var firstProject = await SeedProjectAsync(factory, firstSession.UserId);
        var secondProject = await SeedProjectAsync(factory, secondSession.UserId);
        var analysis = await SeedAnalysisResultAsync(
            factory,
            secondProject.Id,
            AnalysisStatus.Completed,
            1,
            CreateRiskAnalysisPayload(55, 2, true),
            "{\"teamDataIncluded\":true}");

        var response = await authorizedClient.GetAsync($"/api/projects/{firstProject.Id}/risk/results?analysisId={analysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Risk analysis not found");
    }

    [Fact]
    public async Task GetRiskAnalysisHistory_ShouldReturnCompletedAndFailedSummaries()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-history@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisStatus.Completed, 1, CreateRiskAnalysisPayload(42, 6, true), "{\"teamDataIncluded\":true}");
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisStatus.Failed, 2, string.Empty, "{\"teamDataIncluded\":false}");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(2);
        json["data"]![0]!["status"]!.GetValue<string>().Should().Be("failed");
        json["data"]![0]!["riskHealthScore"].Should().BeNull();
        json["data"]![0]!["totalRisksIdentified"].Should().BeNull();
        json["data"]![1]!["status"]!.GetValue<string>().Should().Be("completed");
        json["data"]![1]!["riskHealthScore"]!.GetValue<int>().Should().Be(42);
        json["data"]![1]!["totalRisksIdentified"]!.GetValue<int>().Should().Be(6);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task GetRiskAnalysisHistory_WhenNoAnalysesExist_ShouldReturnEmptyArray()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-history-empty@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(0);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(0);
    }

    private static WebApplicationFactory<Program> CreateFactory(FakeAIApiClient fakeAiClient)
    {
        return new TestApplicationFactory().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAIApiClient>();
                services.AddSingleton<IAIApiClient>(fakeAiClient);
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
        string? description = null,
        DateOnly? startDate = null,
        DateOnly? expectedEndDate = null)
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
            StartDate = startDate,
            ExpectedEndDate = expectedEndDate,
            Status = ProjectStatus.Active
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task SeedTeamMemberAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        string name,
        string? role,
        ExperienceLevel? experienceLevel,
        IEnumerable<(string SkillName, ProficiencyLevel? ProficiencyLevel)> skills)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.TeamMembers.Add(new TeamMember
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
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedRiskInputDataAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        bool readyForAnalysis = true)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.RiskInputData.Add(new RiskInputData
        {
            ProjectId = projectId,
            ProjectType = ProjectType.Web,
            ProjectSize = ProjectSize.Large,
            IndustryDomain = "Retail / E-Commerce",
            BudgetRange = readyForAnalysis ? BudgetRange.From200KTo500K : null,
            TimelineDuration = readyForAnalysis ? TimelineDuration.From6To12Months : null,
            ResourceAvailability = readyForAnalysis ? ResourceAvailability.Adequate : null,
            TeamExperienceLevel = readyForAnalysis ? TeamExperienceLevel.Mixed : null,
            TechnologyComplexity = readyForAnalysis ? TechnologyComplexity.High : null,
            ExternalDependenciesCount = readyForAnalysis ? 5 : null,
            ExternalDependenciesDescription = readyForAnalysis ? "Stripe, FedEx" : null,
            AdditionalContext = "Legacy rewrite"
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task<AnalysisResult> SeedAnalysisResultAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        AnalysisStatus status,
        int version,
        string resultData,
        string? dataSourcesUsed)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var analysis = new AnalysisResult
        {
            ProjectId = projectId,
            AnalysisType = AnalysisType.Risk,
            Status = status,
            Version = version,
            ResultData = resultData,
            DataSourcesUsed = dataSourcesUsed,
            PartialResponse = false
        };

        dbContext.AnalysisResults.Add(analysis);
        await dbContext.SaveChangesAsync();
        return analysis;
    }

    private static async Task SeedPromptTemplatesAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (await dbContext.PromptTemplates.AnyAsync(template => template.TemplateType == AnalysisType.Risk))
            return;

        dbContext.PromptTemplates.Add(new PromptTemplate
        {
            TemplateName = "Risk Assessment Analysis",
            TemplateType = AnalysisType.Risk,
            TemplateContent = """
                              RiskData {{riskInputData}}
                              ProjectContext {{projectContext}}
                              TeamContext {{teamContext}}
                              """,
            Version = 1,
            IsActive = true
        });

        await dbContext.SaveChangesAsync();
    }

    private static string CreateRiskAnalysisPayload(int overallRiskHealthScore, int riskCount, bool teamDataIncluded)
    {
        var identifiedRisks = Enumerable.Range(1, riskCount)
            .Select(index => $$"""
                              {
                                "riskName": "Risk {{index}}",
                                "description": "Description {{index}}",
                                "level": "High",
                                "category": "Technical",
                                "likelihood": "High",
                                "impact": "Medium",
                                "mitigationRecommendation": "Mitigation {{index}}"
                              }
                              """);

        return $$"""
                 {
                   "identifiedRisks": [
                     {{string.Join(",", identifiedRisks)}}
                   ],
                   "overallRiskHealthScore": {{overallRiskHealthScore}},
                   "predictiveWarnings": [
                     {
                       "warning": "Team data included: {{teamDataIncluded.ToString().ToLowerInvariant()}}",
                       "severity": "Warning",
                       "details": "Watch delivery pressure closely."
                     }
                   ],
                   "summaryAndRecommendations": {
                     "summary": "The project carries a risk health score of {{overallRiskHealthScore}}/100.",
                     "actionableRecommendations": [
                       {
                         "priority": "High",
                         "recommendation": "Establish active mitigation tracking",
                         "expectedImpact": "Improves delivery predictability"
                       }
                     ]
                   }
                 }
                 """;
    }

    private sealed class FakeAIApiClient : IAIApiClient
    {
        public Func<string, string, Task<AIApiResponse>> ResponseFactory { get; set; } =
            (_, _) => Task.FromResult(new AIApiResponse { RawResponse = "{}" });

        public List<(string Prompt, string ExpectedFormat)> Requests { get; } = [];

        public Task<AIApiResponse> SendPromptAsync(string prompt, string expectedResponseFormat)
        {
            Requests.Add((prompt, expectedResponseFormat));
            return ResponseFactory(prompt, expectedResponseFormat);
        }

        public Task<bool> IsAvailableAsync()
        {
            return Task.FromResult(true);
        }
    }
}
