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
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class SuccessPredictionContractTests
{
    [Fact]
    public async Task RequestSuccessPrediction_ShouldMatchContract_StoreResult_AndCapturePrompt()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => Task.FromResult(new AIApiResponse
            {
                RawResponse = CreateSuccessPredictionPayload(72, "Medium")
            })
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-prediction@example.com");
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
        await SeedSuccessInputDataAsync(factory, project.Id, ["Page Load Time", "Uptime SLA"]);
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
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Team,
            AnalysisStatus.Completed,
            1,
            CreateTeamAnalysisPayload(),
            null);
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Risk,
            AnalysisStatus.Completed,
            1,
            CreateRiskAnalysisPayload(),
            "{\"teamDataIncluded\":true}");
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/success/predict", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["predictionId"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["successProbability"]!.GetValue<int>().Should().Be(72);
        json["data"]!["confidenceLevel"]!.GetValue<string>().Should().Be("Medium");
        json["data"]!["keySuccessFactors"]!.AsArray().Count.Should().Be(2);
        json["data"]!["keyRiskFactors"]!.AsArray().Count.Should().Be(2);
        json["data"]!["improvementRecommendations"]!.AsArray().Count.Should().Be(2);
        json["data"]!["expectedDeliveryConfidence"]!["onTimeDelivery"]!.GetValue<string>().Should().Be("Medium");
        json["data"]!["dataSourcesUsed"]!["teamData"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["dataSourcesUsed"]!["riskData"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["version"]!.GetValue<int>().Should().Be(1);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeFalse();
        json["meta"]!.AsObject().Count.Should().Be(0);

        fakeAiClient.Requests.Should().ContainSingle();
        fakeAiClient.Requests[0].Prompt.Should().Contain("E-Commerce Platform Redesign");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Retail / E-Commerce");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Page Load Time");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Backend Developer");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Fast decision-making culture");
        fakeAiClient.Requests[0].Prompt.Should().Contain("DevOps capability gap");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Legacy migration complexity");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Create a dedicated mitigation owner");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.AnalysisType == AnalysisType.Success
            && result.Status == AnalysisStatus.Completed
            && result.Version == 1
            && result.DataSourcesUsed!.Contains("\"teamData\":true")
            && result.DataSourcesUsed.Contains("\"riskData\":true"));
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.PredictionCompleted);
    }

    [Fact]
    public async Task RequestSuccessPrediction_WhenNoSuccessDataExists_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-prediction-missing@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/success/predict", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Please enter success prediction data before requesting prediction");
    }

    [Fact]
    public async Task RequestSuccessPrediction_WhenSuccessDataIsInsufficient_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-prediction-not-ready@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedSuccessInputDataAsync(factory, project.Id, readyForPrediction: false);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/success/predict", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Insufficient data for success prediction. Please provide at least project goals clarity, requirements stability, and one execution readiness indicator");
    }

    [Fact]
    public async Task RequestSuccessPrediction_WhenPredictionAlreadyInProgress_ShouldReturnConflict()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-prediction-conflict@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedSuccessInputDataAsync(factory, project.Id);
        await SeedPromptTemplatesAsync(factory);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Success, AnalysisStatus.InProgress, 1, "{}", null);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/success/predict", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("A success prediction is already in progress for this project. Please wait for it to complete");
    }

    [Fact]
    public async Task RequestSuccessPrediction_WhenAiFails_ShouldMarkPredictionFailed()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => throw new ProMan.Application.Common.Exceptions.AIInvalidResponseException()
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-prediction-failure@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedSuccessInputDataAsync(factory, project.Id);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/success/predict", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.AnalysisType == AnalysisType.Success
            && result.Status == AnalysisStatus.Failed);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.PredictionFailed);
    }

    [Fact]
    public async Task RequestSuccessPrediction_WhenNoOptionalDataExists_ShouldPersistFalseDataSources()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => Task.FromResult(new AIApiResponse
            {
                RawResponse = CreateSuccessPredictionPayload(64, "Low")
            })
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-prediction-no-optional@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedSuccessInputDataAsync(factory, project.Id);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/success/predict", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["dataSourcesUsed"]!["teamData"]!.GetValue<bool>().Should().BeFalse();
        json["data"]!["dataSourcesUsed"]!["riskData"]!.GetValue<bool>().Should().BeFalse();
    }

    [Fact]
    public async Task GetSuccessPredictionResult_WithoutPredictionId_ShouldReturnLatestCompletedPrediction()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-results-latest@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Success,
            AnalysisStatus.Completed,
            1,
            CreateSuccessPredictionPayload(55, "Low"),
            "{\"teamData\":false,\"riskData\":false}",
            createdAt: DateTime.UtcNow.AddMinutes(-10),
            updatedAt: DateTime.UtcNow.AddMinutes(-10));
        var latest = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Success,
            AnalysisStatus.Completed,
            2,
            CreateSuccessPredictionPayload(82, "High"),
            "{\"teamData\":true,\"riskData\":true}",
            createdAt: DateTime.UtcNow.AddMinutes(-2),
            updatedAt: DateTime.UtcNow.AddMinutes(-1));

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/results");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["predictionId"]!.GetValue<string>().Should().Be(latest.Id.ToString());
        json["data"]!["successProbability"]!.GetValue<int>().Should().Be(82);
        json["data"]!["version"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task GetSuccessPredictionResult_WithPredictionId_ShouldReturnSpecificPrediction()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-results-specific@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var prediction = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Success,
            AnalysisStatus.Completed,
            1,
            CreateSuccessPredictionPayload(68, "Medium"),
            "{\"teamData\":true,\"riskData\":false}");

        var response = await authorizedClient.GetAsync(
            $"/api/projects/{project.Id}/success/results?predictionId={prediction.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["predictionId"]!.GetValue<string>().Should().Be(prediction.Id.ToString());
        json["data"]!["successProbability"]!.GetValue<int>().Should().Be(68);
    }

    [Fact]
    public async Task GetSuccessPredictionResult_WhenNoCompletedPredictionExists_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-results-missing@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Success, AnalysisStatus.Failed, 1, "{}", null);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/results");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("No success prediction results found for this project");
    }

    [Fact]
    public async Task GetSuccessPredictionResult_WithPredictionIdFromAnotherProject_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-results-owner@example.com");
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-results-other@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, otherSession.AccessToken);
        var ownerProject = await SeedProjectAsync(factory, ownerSession.UserId);
        var otherProject = await SeedProjectAsync(factory, otherSession.UserId);
        var prediction = await SeedAnalysisResultAsync(
            factory,
            ownerProject.Id,
            AnalysisType.Success,
            AnalysisStatus.Completed,
            1,
            CreateSuccessPredictionPayload(74, "Medium"),
            "{\"teamData\":true,\"riskData\":true}");

        var response = await authorizedClient.GetAsync(
            $"/api/projects/{otherProject.Id}/success/results?predictionId={prediction.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Success prediction not found");
    }

    [Fact]
    public async Task GetSuccessPredictionHistory_ShouldReturnCompletedAndFailedPredictionsWithSummaryFields()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-history@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Success,
            AnalysisStatus.Completed,
            1,
            CreateSuccessPredictionPayload(72, "Medium"),
            "{\"teamData\":true,\"riskData\":true}",
            createdAt: DateTime.UtcNow.AddMinutes(-10),
            updatedAt: DateTime.UtcNow.AddMinutes(-10));
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Success,
            AnalysisStatus.Failed,
            2,
            string.Empty,
            "{\"teamData\":false,\"riskData\":true}",
            createdAt: DateTime.UtcNow.AddMinutes(-1),
            updatedAt: DateTime.UtcNow.AddMinutes(-1));

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/predictions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(2);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(2);
        json["data"]![0]!["status"]!.GetValue<string>().Should().Be("failed");
        json["data"]![0]!["successProbability"].Should().BeNull();
        json["data"]![1]!["successProbability"]!.GetValue<int>().Should().Be(72);
        json["data"]![1]!["confidenceLevel"]!.GetValue<string>().Should().Be("Medium");
        json["data"]![1]!["dataSourcesUsed"]!["teamData"]!.GetValue<bool>().Should().BeTrue();
        json["data"]![1]!["dataSourcesUsed"]!["riskData"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task GetSuccessPredictionHistory_WhenNoPredictionsExist_ShouldReturnEmptyArray()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-history-empty@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/predictions");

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

        var project = await dbContext.Projects.FirstAsync(p => p.Id == projectId);
        project.TeamMemberCount++;
        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedSuccessInputDataAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        IEnumerable<string>? kpiNames = null,
        bool readyForPrediction = true)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.SuccessInputData.Add(new SuccessInputData
        {
            ProjectId = projectId,
            ProjectGoalsClarity = 8,
            RequirementsStability = 6,
            StakeholderInvolvement = StakeholderInvolvement.High,
            TeamCapabilityAlignment = readyForPrediction ? 7 : null,
            ToolTechnologyReadiness = readyForPrediction ? 7 : null,
            RiskMitigationPlanning = readyForPrediction ? RiskMitigationPlanning.Moderate : null,
            HistoricalPerformance = HistoricalPerformance.Good,
            QualityBenchmarks = 8,
            AdditionalContext = "The team has delivered similar projects before.",
            ExpectedKPIs = (kpiNames ?? ["Page Load Time"])
                .Select(name => new ExpectedKPI
                {
                    KpiName = name,
                    TargetValue = "1",
                    Unit = "unit"
                })
                .ToList()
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
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var analysis = new AnalysisResult
        {
            ProjectId = projectId,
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

    private static async Task SeedPromptTemplatesAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (await dbContext.PromptTemplates.AnyAsync(template => template.TemplateType == AnalysisType.Success))
            return;

        dbContext.PromptTemplates.Add(new PromptTemplate
        {
            TemplateName = "Success Prediction Analysis",
            TemplateType = AnalysisType.Success,
            TemplateContent = """
                              SuccessInput {{successInputData}}
                              ProjectContext {{projectContext}}
                              TeamContext {{teamContext}}
                              RiskContext {{riskContext}}
                              """,
            Version = 1,
            IsActive = true
        });

        await dbContext.SaveChangesAsync();
    }

    private static string CreateSuccessPredictionPayload(int successProbability, string confidenceLevel)
    {
        var payload = new SuccessPredictionResponseDto
        {
            SuccessProbability = successProbability,
            ConfidenceLevel = confidenceLevel,
            KeySuccessFactors =
            [
                new SuccessFactorDto
                {
                    Factor = "Strong stakeholder engagement",
                    Impact = "High",
                    Details = "Stakeholders are engaged through bi-weekly reviews."
                },
                new SuccessFactorDto
                {
                    Factor = "Aligned technical capability",
                    Impact = "Medium",
                    Details = "The existing team covers most required technologies."
                }
            ],
            KeyRiskFactors =
            [
                new SuccessFactorDto
                {
                    Factor = "Requirements volatility",
                    Impact = "High",
                    Details = "Moderate requirements stability can affect delivery dates."
                },
                new SuccessFactorDto
                {
                    Factor = "Infrastructure capability gap",
                    Impact = "Medium",
                    Details = "DevOps enablement is not yet mature."
                }
            ],
            ImprovementRecommendations =
            [
                new SuccessImprovementRecommendationDto
                {
                    Priority = "High",
                    Recommendation = "Stabilize requirements before sprint one",
                    ExpectedImpactOnSuccess = "Could improve delivery predictability by 8-10%"
                },
                new SuccessImprovementRecommendationDto
                {
                    Priority = "Medium",
                    Recommendation = "Automate KPI monitoring",
                    ExpectedImpactOnSuccess = "Improves early warning visibility"
                }
            ],
            ExpectedDeliveryConfidence = new SuccessExpectedDeliveryConfidenceDto
            {
                OnTimeDelivery = "Medium",
                OnBudget = "Medium",
                QualityTargetsMet = "High"
            },
            Summary = $"The project has a {successProbability}% predicted success probability."
        };

        return JsonSerializer.Serialize(payload);
    }

    private static string CreateTeamAnalysisPayload()
    {
        var payload = new TeamAnalysisResponseDto
        {
            TeamCompositionBalance = new TeamCompositionBalanceDto
            {
                OverallScore = 74,
                Details = "Balanced team with minor delivery gaps.",
                RoleBalance = "Backend and frontend roles are covered.",
                ExperienceBalance = "Mostly mid-to-senior engineers."
            },
            SkillCoverageAnalysis = new TeamSkillCoverageAnalysisDto
            {
                CoverageScore = 69,
                WellCoveredSkills = ["Java", "React"],
                Gaps = ["DevOps automation"],
                Redundancies = []
            },
            CapabilityGaps =
            [
                new TeamCapabilityGapDto
                {
                    GapName = "DevOps capability gap",
                    Severity = "High",
                    Description = "No dedicated DevOps ownership",
                    Recommendation = "Add DevOps support"
                }
            ],
            TeamStrengths = ["Fast decision-making culture", "Strong backend expertise"],
            OptimizationRecommendations =
            [
                new TeamOptimizationRecommendationDto
                {
                    Priority = "High",
                    Recommendation = "Strengthen deployment automation",
                    ExpectedImpact = "Improves delivery velocity"
                }
            ],
            ConfidenceLevel = "high",
            Summary = "The team is capable but missing DevOps maturity."
        };

        return JsonSerializer.Serialize(payload);
    }

    private static string CreateRiskAnalysisPayload()
    {
        var payload = new RiskAnalysisResponseDto
        {
            OverallRiskHealthScore = 42,
            IdentifiedRisks =
            [
                new IdentifiedRiskDto
                {
                    RiskName = "Legacy migration complexity",
                    Description = "Migration to the new platform is complex.",
                    Level = "Critical",
                    Category = "Technical",
                    Likelihood = "High",
                    Impact = "High",
                    MitigationRecommendation = "Create a dedicated mitigation owner"
                },
                new IdentifiedRiskDto
                {
                    RiskName = "Vendor dependency delay",
                    Description = "Third-party integration lead time is uncertain.",
                    Level = "High",
                    Category = "External",
                    Likelihood = "Medium",
                    Impact = "High",
                    MitigationRecommendation = "Establish vendor checkpoints"
                }
            ],
            PredictiveWarnings =
            [
                new RiskPredictiveWarningDto
                {
                    Warning = "Delivery pressure may increase",
                    Severity = "Warning",
                    Details = "Risk concentration is highest during migration."
                }
            ],
            SummaryAndRecommendations = new RiskSummaryAndRecommendationsDto
            {
                Summary = "The project carries elevated technical delivery risk.",
                ActionableRecommendations =
                [
                    new RiskActionableRecommendationDto
                    {
                        Priority = "High",
                        Recommendation = "Create a dedicated mitigation owner",
                        ExpectedImpact = "Improves mitigation accountability"
                    }
                ]
            }
        };

        return JsonSerializer.Serialize(payload);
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
