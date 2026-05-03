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

public class TeamAnalysisContractTests
{
    [Fact]
    public async Task RequestIndividualAnalysis_ShouldMatchContract_StoreResult_AndCapturePrompt()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => Task.FromResult(new AIApiResponse
            {
                RawResponse = """
                              {
                                "skillsAdequacyAssessment": {
                                  "overallScore": 85,
                                  "details": "Strong technical proficiency",
                                  "skillBreakdown": [
                                    {
                                      "skillName": "Java",
                                      "adequacy": "Expert",
                                      "notes": "Excellent project alignment"
                                    }
                                  ]
                                },
                                "roleFitEvaluation": {
                                  "fitScore": 90,
                                  "fitLevel": "ExcellentFit",
                                  "details": "Excellent fit for the current role",
                                  "suggestedRoles": ["Backend Lead"]
                                },
                                "performancePotential": {
                                  "potentialLevel": "High",
                                  "details": "High growth potential",
                                  "growthAreas": ["Kubernetes"]
                                },
                                "developmentRecommendations": [
                                  {
                                    "priority": "High",
                                    "recommendation": "Complete Kubernetes training",
                                    "expectedImpact": "Improves deployment autonomy",
                                    "timeframe": "2 months"
                                  }
                                ],
                                "summary": "Alex is a strong backend engineer."
                              }
                              """
            })
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-analysis@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "E-Commerce Platform Redesign", ProjectType.Web, "Retail / E-Commerce", "Platform overhaul");
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert),
            ("Spring Boot", ProficiencyLevel.Advanced)
        ]);
        await SeedPromptTemplatesAsync(factory);
        await SeedMemberNoteAsync(factory, member.Id, "Recent Note", "Demonstrates strong ownership");

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/members/{member.Id}/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisType"]!.GetValue<string>().Should().Be("Individual");
        json["data"]!["memberId"]!.GetValue<string>().Should().Be(member.Id.ToString());
        json["data"]!["memberName"]!.GetValue<string>().Should().Be("Alex Chen");
        json["data"]!["skillsAdequacyAssessment"]!["overallScore"]!.GetValue<int>().Should().Be(85);
        json["data"]!["roleFitEvaluation"]!["fitLevel"]!.GetValue<string>().Should().Be("ExcellentFit");
        json["data"]!["performancePotential"]!["potentialLevel"]!.GetValue<string>().Should().Be("High");
        json["data"]!["developmentRecommendations"]!.AsArray().Count.Should().Be(1);
        json["data"]!["summary"]!.GetValue<string>().Should().Be("Alex is a strong backend engineer.");
        json["data"]!["version"]!.GetValue<int>().Should().Be(1);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeFalse();
        json["meta"]!.AsObject().Count.Should().Be(0);

        fakeAiClient.Requests.Should().ContainSingle();
        fakeAiClient.Requests[0].Prompt.Should().Contain("E-Commerce Platform Redesign");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Web");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Retail / E-Commerce");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Alex Chen");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Java");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Demonstrates strong ownership");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.MemberId == member.Id
            && result.AnalysisType == AnalysisType.Individual
            && result.Status == AnalysisStatus.Completed
            && result.Version == 1);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.IndividualAnalysisCompleted);
    }

    [Fact]
    public async Task RequestIndividualAnalysis_WhenMemberHasNoSkills_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-no-skills@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/members/{member.Id}/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Insufficient member data for analysis. Please add at least a name and one skill");
    }

    [Fact]
    public async Task RequestIndividualAnalysis_WhenAnalysisAlreadyInProgress_ShouldReturnConflict()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-conflict@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedPromptTemplatesAsync(factory);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.InProgress, member.Id, 1);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/members/{member.Id}/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("An analysis is already in progress for this team member. Please wait for it to complete");
    }

    [Fact]
    public async Task RequestIndividualAnalysis_WhenAiFails_ShouldMarkAnalysisFailed()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => throw new ProMan.Application.Common.Exceptions.AIInvalidResponseException()
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-failure@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/members/{member.Id}/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.MemberId == member.Id
            && result.AnalysisType == AnalysisType.Individual
            && result.Status == AnalysisStatus.Failed);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.IndividualAnalysisFailed);
    }

    [Fact]
    public async Task RequestIndividualAnalysis_WhenResponseIsPartial_ShouldReturnPartialResponseTrue()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => Task.FromResult(new AIApiResponse
            {
                RawResponse = """
                              {
                                "skillsAdequacyAssessment": {
                                  "overallScore": 85,
                                  "details": "Strong technical proficiency",
                                  "skillBreakdown": [
                                    {
                                      "skillName": "Java",
                                      "adequacy": "Expert",
                                      "notes": "Excellent project alignment"
                                    }
                                  ]
                                },
                                "roleFitEvaluation": {
                                  "fitScore": 90,
                                  "fitLevel": "ExcellentFit",
                                  "details": "Excellent fit for the current role",
                                  "suggestedRoles": ["Backend Lead"]
                                },
                                "performancePotential": {
                                  "potentialLevel": "High",
                                  "details": "High growth potential",
                                  "growthAreas": []
                                },
                                "developmentRecommendations": [
                                  {
                                    "priority": "High",
                                    "recommendation": "Complete Kubernetes training",
                                    "expectedImpact": "Improves deployment autonomy",
                                    "timeframe": "2 months"
                                  }
                                ],
                                "summary": "Alex is a strong backend engineer."
                              }
                              """
            })
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-partial@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/members/{member.Id}/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeTrue();

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.MemberId == member.Id
            && result.AnalysisType == AnalysisType.Individual
            && result.Status == AnalysisStatus.Completed
            && result.PartialResponse);
    }

    [Fact]
    public async Task RequestTeamAnalysis_ShouldMatchContract_StoreResult_AndCapturePrompt()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => Task.FromResult(new AIApiResponse
            {
                RawResponse = """
                              {
                                "teamCompositionBalance": {
                                  "overallScore": 72,
                                  "details": "Balanced core team",
                                  "roleBalance": "Missing QA role",
                                  "experienceBalance": "Good senior-mid balance"
                                },
                                "skillCoverageAnalysis": {
                                  "coverageScore": 68,
                                  "wellCoveredSkills": ["Java", "React"],
                                  "gaps": ["Kubernetes"],
                                  "redundancies": ["HTML/CSS"]
                                },
                                "capabilityGaps": [
                                  {
                                    "gapName": "DevOps",
                                    "severity": "High",
                                    "description": "No strong DevOps coverage",
                                    "recommendation": "Add DevOps support"
                                  }
                                ],
                                "teamStrengths": ["Strong backend foundation"],
                                "optimizationRecommendations": [
                                  {
                                    "priority": "High",
                                    "recommendation": "Hire DevOps engineer",
                                    "expectedImpact": "Improves delivery stability"
                                  }
                                ],
                                "summary": "The team is solid but needs infrastructure support."
                              }
                              """
            })
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-analysis@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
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
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/team/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisType"]!.GetValue<string>().Should().Be("Team");
        json["data"]!["teamCompositionBalance"]!["overallScore"]!.GetValue<int>().Should().Be(72);
        json["data"]!["skillCoverageAnalysis"]!["coverageScore"]!.GetValue<int>().Should().Be(68);
        json["data"]!["capabilityGaps"]!.AsArray().Count.Should().Be(1);
        json["data"]!["teamStrengths"]!.AsArray().Count.Should().Be(1);
        json["data"]!["optimizationRecommendations"]!.AsArray().Count.Should().Be(1);
        json["data"]!["summary"]!.GetValue<string>().Should().Be("The team is solid but needs infrastructure support.");
        json["data"]!["version"]!.GetValue<int>().Should().Be(1);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeFalse();

        fakeAiClient.Requests.Should().ContainSingle();
        fakeAiClient.Requests[0].Prompt.Should().Contain("Alex Chen");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Maya Patel");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Web");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Retail / E-Commerce");
        fakeAiClient.Requests[0].Prompt.Should().Contain("2");
        fakeAiClient.Requests[0].Prompt.Should().Contain("Platform overhaul");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.AnalysisType == AnalysisType.Team
            && result.Status == AnalysisStatus.Completed
            && result.Version == 1);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.TeamAnalysisCompleted);
    }

    [Fact]
    public async Task RequestTeamAnalysis_WhenNoMembers_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-empty@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/team/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Cannot analyze an empty team. Please add team members first");
    }

    [Fact]
    public async Task RequestTeamAnalysis_WhenAnalysisAlreadyInProgress_ShouldReturnConflict()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-conflict@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedPromptTemplatesAsync(factory);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.InProgress, null, 1);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/team/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("A team analysis is already in progress for this project. Please wait for it to complete");
    }

    [Fact]
    public async Task RequestTeamAnalysis_WhenAiFails_ShouldMarkAnalysisFailed()
    {
        var fakeAiClient = new FakeAIApiClient
        {
            ResponseFactory = (_, _) => throw new ProMan.Application.Common.Exceptions.AIServiceUnavailableException()
        };

        await using var factory = CreateFactory(fakeAiClient);
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-failure@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedPromptTemplatesAsync(factory);

        var response = await authorizedClient.PostAsync($"/api/projects/{project.Id}/team/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Should().Contain(result =>
            result.ProjectId == project.Id
            && result.AnalysisType == AnalysisType.Team
            && result.Status == AnalysisStatus.Failed);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.TeamAnalysisFailed);
    }

    [Fact]
    public async Task GetAnalysisHistory_ShouldSupportFilters_AndReturnTotalCount()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "analysis-history@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var alex = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        var maya = await SeedTeamMemberAsync(factory, project.Id, "Maya Patel", skills:
        [
            ("React", ProficiencyLevel.Expert)
        ]);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Completed, alex.Id, 1);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Completed, maya.Id, 1);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.Completed, null, 1);

        var response = await authorizedClient.GetAsync(
            $"/api/projects/{project.Id}/team/analyses?analysisType=Individual&memberId={alex.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(1);
        json["data"]![0]!["analysisType"]!.GetValue<string>().Should().Be("Individual");
        json["data"]![0]!["memberName"]!.GetValue<string>().Should().Be("Alex Chen");
        json["data"]![0]!["memberId"]!.GetValue<string>().Should().Be(alex.Id.ToString());
        json["data"]![0]!["status"]!.GetValue<string>().Should().Be("completed");
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(1);
    }

    [Fact]
    public async Task GetAnalysisHistory_ForTeamAnalyses_ShouldReturnAllVersionsNewestFirst()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-history-versions@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.Completed, null, 4);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.Completed, null, 6);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.Completed, null, 5);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Completed, member.Id, 1);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses?analysisType=Team");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(3);
        json["data"]!.AsArray()
            .Select(item => item!["version"]!.GetValue<int>())
            .Should()
            .Equal(6, 5, 4);
        json["data"]!.AsArray()
            .Select(item => item!["analysisType"]!.GetValue<string>())
            .Should()
            .OnlyContain(analysisType => analysisType == "Team");
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(3);
    }

    [Fact]
    public async Task GetIndividualAnalysisHistory_ShouldReturnAllMemberVersionsNewestFirst()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-history-versions@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var alex = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        var maya = await SeedTeamMemberAsync(factory, project.Id, "Maya Patel", skills:
        [
            ("React", ProficiencyLevel.Expert)
        ]);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Completed, alex.Id, 1);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Completed, alex.Id, 3);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Completed, alex.Id, 2);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Completed, maya.Id, 5);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.Completed, null, 4);

        var response = await authorizedClient.GetAsync(
            $"/api/projects/{project.Id}/members/{alex.Id}/analysis/analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(3);
        json["data"]!.AsArray()
            .Select(item => item!["version"]!.GetValue<int>())
            .Should()
            .Equal(3, 2, 1);
        json["data"]!.AsArray()
            .Select(item => item!["memberId"]!.GetValue<string>())
            .Should()
            .OnlyContain(memberId => memberId == alex.Id.ToString());
        json["data"]!.AsArray()
            .Select(item => item!["analysisType"]!.GetValue<string>())
            .Should()
            .OnlyContain(analysisType => analysisType == "Individual");
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(3);
    }

    [Fact]
    public async Task GetAnalysisHistory_WhenNoAnalyses_ShouldReturnEmptyArray()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "analysis-empty@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(0);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(0);
    }

    [Fact]
    public async Task GetAnalysisHistory_WithInvalidAnalysisType_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "analysis-invalid-type@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses?analysisType=Risk");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Invalid analysis type. Allowed values: Individual, Team");
    }

    [Fact]
    public async Task GetAnalysisHistory_WithMissingMemberFilter_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "analysis-missing-member@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses?memberId={Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
    }

    [Fact]
    public async Task GetTeamAnalysisResult_ShouldReturnRequestedCompletedAnalysis()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-result@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var analysis = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Team,
            AnalysisStatus.Completed,
            null,
            2,
            CreateTeamAnalysisPayload(),
            partialResponse: true);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses/{analysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisId"]!.GetValue<string>().Should().Be(analysis.Id.ToString());
        json["data"]!["analysisType"]!.GetValue<string>().Should().Be("Team");
        json["data"]!["teamCompositionBalance"]!["overallScore"]!.GetValue<int>().Should().Be(72);
        json["data"]!["skillCoverageAnalysis"]!["coverageScore"]!.GetValue<int>().Should().Be(68);
        json["data"]!["capabilityGaps"]!.AsArray().Count.Should().Be(1);
        json["data"]!["teamStrengths"]!.AsArray().Count.Should().Be(3);
        json["data"]!["optimizationRecommendations"]!.AsArray().Count.Should().Be(1);
        json["data"]!["summary"]!.GetValue<string>().Should().Be("The team has strong foundations but critical gaps in DevOps and QA.");
        json["data"]!["version"]!.GetValue<int>().Should().Be(2);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeTrue();
        json["data"]!["timestamp"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetLatestTeamAnalysisResult_WithoutAnalysisId_ShouldReturnLatestCompletedAnalysis()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-latest-result@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var first = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Team,
            AnalysisStatus.Completed,
            null,
            1,
            CreateTeamAnalysisPayload());
        var latest = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Team,
            AnalysisStatus.Completed,
            null,
            2,
            CreateTeamAnalysisPayload(),
            partialResponse: true);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/results");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisId"]!.GetValue<string>().Should().Be(latest.Id.ToString());
        json["data"]!["version"]!.GetValue<int>().Should().Be(2);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeTrue();
        first.Id.Should().NotBe(latest.Id);
    }

    [Fact]
    public async Task GetLatestTeamAnalysisResult_WhenNoCompletedAnalysisExists_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-latest-result-missing@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Team, AnalysisStatus.Failed, null, 1, "{}");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/results");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("No team analysis results found for this project");
    }

    [Fact]
    public async Task GetTeamAnalysisResult_WithUnknownAnalysisId_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-result-missing@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team analysis not found for this project");
    }

    [Fact]
    public async Task GetTeamAnalysisResult_WithAnalysisFromAnotherProject_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var firstSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-result-owner-a@example.com");
        var secondSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-result-owner-b@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, firstSession.AccessToken);
        var firstProject = await SeedProjectAsync(factory, firstSession.UserId);
        var secondProject = await SeedProjectAsync(factory, secondSession.UserId);
        var analysis = await SeedAnalysisResultAsync(
            factory,
            secondProject.Id,
            AnalysisType.Team,
            AnalysisStatus.Completed,
            null,
            1,
            CreateTeamAnalysisPayload());

        var response = await authorizedClient.GetAsync($"/api/projects/{firstProject.Id}/team/analyses/{analysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team analysis not found for this project");
    }

    [Fact]
    public async Task GetTeamAnalysisResult_WithInvalidAnalysisId_ShouldReturnBadRequest()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-result-invalid-id@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/team/analyses/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid analysisId format");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetIndividualAnalysisResult_WithoutAnalysisId_ShouldReturnLatestCompletedAnalysis()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-result-latest@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Individual,
            AnalysisStatus.Completed,
            member.Id,
            1,
            CreateIndividualAnalysisPayload());
        var latest = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Individual,
            AnalysisStatus.Completed,
            member.Id,
            2,
            CreateIndividualAnalysisPayload(),
            partialResponse: true);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{member.Id}/analysis/results");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisId"]!.GetValue<string>().Should().Be(latest.Id.ToString());
        json["data"]!["memberId"]!.GetValue<string>().Should().Be(member.Id.ToString());
        json["data"]!["memberName"]!.GetValue<string>().Should().Be("Alex Chen");
        json["data"]!["analysisType"]!.GetValue<string>().Should().Be("Individual");
        json["data"]!["version"]!.GetValue<int>().Should().Be(2);
        json["data"]!["partialResponse"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task GetIndividualAnalysisResult_WithSpecificAnalysisId_ShouldReturnRequestedAnalysis()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-result-specific@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        var analysis = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Individual,
            AnalysisStatus.Completed,
            member.Id,
            3,
            CreateIndividualAnalysisPayload());

        var response = await authorizedClient.GetAsync(
            $"/api/projects/{project.Id}/members/{member.Id}/analysis/results?analysisId={analysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["analysisId"]!.GetValue<string>().Should().Be(analysis.Id.ToString());
        json["data"]!["version"]!.GetValue<int>().Should().Be(3);
        json["data"]!["memberName"]!.GetValue<string>().Should().Be("Alex Chen");
    }

    [Fact]
    public async Task GetIndividualAnalysisResult_WhenNoCompletedAnalysisExists_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-result-missing@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        await SeedAnalysisResultAsync(factory, project.Id, AnalysisType.Individual, AnalysisStatus.Failed, member.Id, 1, "{}");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{member.Id}/analysis/results");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("No individual analysis results found for this team member");
    }

    [Fact]
    public async Task GetIndividualAnalysisResult_WithAnalysisFromAnotherMember_ShouldReturnNotFound()
    {
        await using var factory = CreateFactory(new FakeAIApiClient());
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "individual-result-other-member@example.com");
        var authorizedClient = CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var alex = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", skills:
        [
            ("Java", ProficiencyLevel.Expert)
        ]);
        var maya = await SeedTeamMemberAsync(factory, project.Id, "Maya Patel", skills:
        [
            ("React", ProficiencyLevel.Expert)
        ]);
        var analysis = await SeedAnalysisResultAsync(
            factory,
            project.Id,
            AnalysisType.Individual,
            AnalysisStatus.Completed,
            alex.Id,
            1,
            CreateIndividualAnalysisPayload());

        var response = await authorizedClient.GetAsync(
            $"/api/projects/{project.Id}/members/{maya.Id}/analysis/results?analysisId={analysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Individual analysis not found for this team member");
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
            Skills = (skills ?? []).Select(skill => new Skill
            {
                SkillName = skill.SkillName,
                ProficiencyLevel = skill.ProficiencyLevel
            }).ToList()
        };

        dbContext.TeamMembers.Add(member);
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

    private static async Task<AnalysisResult> SeedAnalysisResultAsync(
        WebApplicationFactory<Program> factory,
        Guid projectId,
        AnalysisType analysisType,
        AnalysisStatus status,
        Guid? memberId,
        int version,
        string resultData = "{}",
        bool partialResponse = false)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var analysisResult = new AnalysisResult
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            MemberId = memberId,
            AnalysisType = analysisType,
            Status = status,
            Version = version,
            ResultData = resultData,
            PartialResponse = partialResponse
        };

        dbContext.AnalysisResults.Add(analysisResult);
        await dbContext.SaveChangesAsync();
        return analysisResult;
    }

    private static string CreateTeamAnalysisPayload()
    {
        var payload = new TeamAnalysisResponseDto
        {
            TeamCompositionBalance = new TeamCompositionBalanceDto
            {
                OverallScore = 72,
                Details = "The team has a solid backend foundation but is frontend-heavy relative to infrastructure needs.",
                RoleBalance = "Missing QA and DevOps roles may create bottlenecks.",
                ExperienceBalance = "Balanced mix of Senior, Mid, and Junior members."
            },
            SkillCoverageAnalysis = new TeamSkillCoverageAnalysisDto
            {
                CoverageScore = 68,
                WellCoveredSkills = ["Java", "React", "PostgreSQL", "Spring Boot", "TypeScript"],
                Gaps = ["Kubernetes", "CI/CD", "Security Testing"],
                Redundancies = ["Basic HTML/CSS"]
            },
            CapabilityGaps =
            [
                new TeamCapabilityGapDto
                {
                    GapName = "DevOps & Infrastructure",
                    Severity = "High",
                    Description = "No CI/CD or Kubernetes expertise.",
                    Recommendation = "Add DevOps engineer or train team."
                }
            ],
            TeamStrengths = ["Strong backend foundation", "Modern frontend stack", "Balanced experience levels"],
            OptimizationRecommendations =
            [
                new TeamOptimizationRecommendationDto
                {
                    Priority = "High",
                    Recommendation = "Hire DevOps engineer",
                    ExpectedImpact = "Improve deployment speed and stability"
                }
            ],
            Summary = "The team has strong foundations but critical gaps in DevOps and QA."
        };

        return JsonSerializer.Serialize(payload);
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
                    Recommendation = "Complete Kubernetes training",
                    ExpectedImpact = "Improves deployment autonomy",
                    Timeframe = "2 months"
                }
            ],
            Summary = "Alex is a strong backend engineer."
        };

        return JsonSerializer.Serialize(payload);
    }

    private static async Task SeedPromptTemplatesAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (await dbContext.PromptTemplates.AnyAsync())
            return;

        dbContext.PromptTemplates.AddRange(
            new PromptTemplate
            {
                TemplateName = "Individual Member Analysis",
                TemplateType = AnalysisType.Individual,
                TemplateContent = """
                                  Project {{projectName}}
                                  Type {{projectType}}
                                  Industry {{industryDomain}}
                                  Member {{memberName}}
                                  Role {{memberRole}}
                                  Experience {{memberExperienceLevel}}
                                  Skills {{memberSkills}}
                                  Notes {{memberNotes}}
                                  """,
                Version = 1,
                IsActive = true
            },
            new PromptTemplate
            {
                TemplateName = "Team Optimization Analysis",
                TemplateType = AnalysisType.Team,
                TemplateContent = """
                                  Project {{projectName}}
                                  Type {{projectType}}
                                  Industry {{industryDomain}}
                                  TeamSize {{teamSize}}
                                  Description {{projectDescription}}
                                  Team {{teamMembers}}
                                  """,
                Version = 1,
                IsActive = true
            });

        await dbContext.SaveChangesAsync();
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
