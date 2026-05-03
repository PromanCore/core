using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class RiskDataContractTests
{
    [Fact]
    public async Task EnterRiskData_ShouldCreateRecord_ReturnPrefillSuggestions_AndLogActivity()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-enter@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, "Risk Project", ProjectType.Web, "Retail / E-Commerce");

        await SeedTeamMemberAsync(factory, project.Id, "Junior One", ExperienceLevel.Junior, ProficiencyLevel.Intermediate);
        await SeedTeamMemberAsync(factory, project.Id, "Junior Two", ExperienceLevel.Junior, ProficiencyLevel.Intermediate);
        await SeedTeamMemberAsync(factory, project.Id, "Mid One", ExperienceLevel.Mid, ProficiencyLevel.Advanced);
        await SeedTeamMemberAsync(factory, project.Id, "Mid Two", ExperienceLevel.Mid, ProficiencyLevel.Advanced);
        await SeedTeamMemberAsync(factory, project.Id, "Mid Three", ExperienceLevel.Mid, ProficiencyLevel.Advanced);
        await SeedTeamMemberAsync(factory, project.Id, "Senior One", ExperienceLevel.Senior, ProficiencyLevel.Expert);
        await SeedTeamMemberAsync(factory, project.Id, "Senior Two", ExperienceLevel.Senior, ProficiencyLevel.Expert);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectCharacteristics = new
                {
                    projectType = "Web",
                    projectSize = "Large",
                    industryDomain = "Retail / E-Commerce"
                },
                projectConstraints = new
                {
                    budgetRange = "200K-500K",
                    timelineDuration = "6-12Months",
                    resourceAvailability = "Adequate"
                },
                operationalFactors = new
                {
                    teamExperienceLevel = "Mixed",
                    technologyComplexity = "High",
                    externalDependencies = new
                    {
                        count = 5,
                        description = "Stripe, FedEx, SendGrid"
                    }
                },
                additionalContext = "Legacy rewrite"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["id"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["projectCharacteristics"]!["projectType"]!.GetValue<string>().Should().Be("Web");
        json["data"]!["projectCharacteristics"]!["projectSize"]!.GetValue<string>().Should().Be("Large");
        json["data"]!["projectConstraints"]!["budgetRange"]!.GetValue<string>().Should().Be("200K-500K");
        json["data"]!["operationalFactors"]!["externalDependencies"]!["count"]!.GetValue<int>().Should().Be(5);
        json["data"]!["additionalContext"]!.GetValue<string>().Should().Be("Legacy rewrite");
        json["meta"]!["preFillSuggestions"]!["projectType"]!["suggestedValue"]!.GetValue<string>().Should().Be("Web");
        json["meta"]!["preFillSuggestions"]!["projectType"]!["source"]!.GetValue<string>().Should().Be("project");
        json["meta"]!["preFillSuggestions"]!["industryDomain"]!["suggestedValue"]!.GetValue<string>().Should().Be("Retail / E-Commerce");
        json["meta"]!["preFillSuggestions"]!["teamExperienceLevel"]!["suggestedValue"]!.GetValue<string>().Should().Be("Mixed");
        json["meta"]!["preFillSuggestions"]!["teamExperienceLevel"]!["source"]!.GetValue<string>().Should().Be("teamData");
        json["meta"]!["preFillSuggestions"]!["teamExperienceLevel"]!["details"]!.GetValue<string>()
            .Should().Contain("2 Junior")
            .And.Contain("3 Mid")
            .And.Contain("2 Senior");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.RiskInputData.Should().Contain(data => data.ProjectId == project.Id && data.ProjectSize == ProjectSize.Large);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.RiskDataEntered);
    }

    [Fact]
    public async Task EnterRiskData_WhenDataAlreadyExists_ShouldReturnExistingRecord()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-existing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var riskData = await SeedRiskInputDataAsync(factory, project.Id);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectCharacteristics = new
                {
                    projectSize = "Large"
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["id"]!.GetValue<string>().Should().Be(riskData.Id.ToString());
        json["meta"]!["existingDataFound"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task EnterRiskData_WithoutProjectSize_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-missing-size@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectCharacteristics = new
                {
                    projectType = "Web"
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Project size is required");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("projectCharacteristics.projectSize");
    }

    [Fact]
    public async Task EnterRiskData_WithInvalidBudgetRange_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-invalid-budget@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectCharacteristics = new
                {
                    projectSize = "Large"
                },
                projectConstraints = new
                {
                    budgetRange = "100K-250K"
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid field values");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("projectConstraints.budgetRange");
        json["error"]!["details"]![0]!["message"]!.GetValue<string>()
            .Should().Be("Invalid budget range. Allowed values: Under50K, 50K-200K, 200K-500K, 500K-1M, Over1M");
    }

    [Fact]
    public async Task EnterRiskData_WithInvalidExternalDependenciesCount_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-invalid-count@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectCharacteristics = new
                {
                    projectSize = "Large"
                },
                operationalFactors = new
                {
                    externalDependencies = new
                    {
                        count = 51
                    }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid field values");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("operationalFactors.externalDependencies.count");
        json["error"]!["details"]![0]!["message"]!.GetValue<string>()
            .Should().Be("External dependencies count must be an integer between 0 and 50");
    }

    [Fact]
    public async Task EnterRiskData_OnArchivedProject_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-archived@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, status: ProjectStatus.Archived, archivedAt: DateTime.UtcNow);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectCharacteristics = new
                {
                    projectSize = "Large"
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Archived projects cannot be modified");
    }

    [Fact]
    public async Task UpdateRiskData_ShouldUseMergeStrategy_AndLogActivity()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-update@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, projectType: ProjectType.Web, industryDomain: "Retail / E-Commerce");
        await SeedRiskInputDataAsync(factory, project.Id);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectConstraints = new
                {
                    budgetRange = "500K-1M"
                },
                operationalFactors = new
                {
                    technologyComplexity = "VeryHigh"
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["projectCharacteristics"]!["projectType"]!.GetValue<string>().Should().Be("Web");
        json["data"]!["projectCharacteristics"]!["projectSize"]!.GetValue<string>().Should().Be("Large");
        json["data"]!["projectConstraints"]!["budgetRange"]!.GetValue<string>().Should().Be("500K-1M");
        json["data"]!["projectConstraints"]!["timelineDuration"]!.GetValue<string>().Should().Be("6-12Months");
        json["data"]!["operationalFactors"]!["technologyComplexity"]!.GetValue<string>().Should().Be("VeryHigh");
        json["data"]!["operationalFactors"]!["teamExperienceLevel"]!.GetValue<string>().Should().Be("Mixed");
        json["meta"]!.AsObject().Count.Should().Be(0);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.RiskDataUpdated);
    }

    [Fact]
    public async Task UpdateRiskData_WithoutAnyFields_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-update-empty@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedRiskInputDataAsync(factory, project.Id);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new { }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("At least one field must be provided for update");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task UpdateRiskData_WhenNoDataExists_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-update-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/risk/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                projectConstraints = new
                {
                    budgetRange = "500K-1M"
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("No risk data found for this project. Please enter risk data first");
    }

    [Fact]
    public async Task GetRiskInputData_WhenDataExistsAndReady_ShouldReturnDataWithReadyForAnalysisTrue()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-get-ready@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedRiskInputDataAsync(factory, project.Id);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/data");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["projectCharacteristics"]!["projectSize"]!.GetValue<string>().Should().Be("Large");
        json["meta"]!["readyForAnalysis"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task GetRiskInputData_WhenDataExistsButNotReady_ShouldReturnReadyForAnalysisFalse()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-get-not-ready@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedRiskInputDataAsync(factory, project.Id, readyForAnalysis: false);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/data");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["projectCharacteristics"]!["projectSize"]!.GetValue<string>().Should().Be("Large");
        json["meta"]!["readyForAnalysis"]!.GetValue<bool>().Should().BeFalse();
    }

    [Fact]
    public async Task GetRiskInputData_WhenNoDataExists_ShouldReturnNullDataAndReadyForAnalysisFalse()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "risk-get-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/risk/data");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"].Should().BeNull();
        json["meta"]!["readyForAnalysis"]!.GetValue<bool>().Should().BeFalse();
    }

    private static async Task<Project> SeedProjectAsync(
        TestApplicationFactory factory,
        Guid ownerId,
        string projectName = "Risk Project",
        ProjectType? projectType = ProjectType.Web,
        string? industryDomain = "Retail",
        ProjectStatus status = ProjectStatus.Active,
        DateTime? archivedAt = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = projectName,
            ProjectType = projectType,
            IndustryDomain = industryDomain,
            Status = status,
            ArchivedAt = archivedAt
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task SeedTeamMemberAsync(
        TestApplicationFactory factory,
        Guid projectId,
        string name,
        ExperienceLevel experienceLevel,
        ProficiencyLevel proficiencyLevel)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.TeamMembers.Add(new TeamMember
        {
            ProjectId = projectId,
            Name = name,
            ExperienceLevel = experienceLevel,
            Skills =
            [
                new Skill
                {
                    SkillName = "Core Skill",
                    ProficiencyLevel = proficiencyLevel
                }
            ]
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task<RiskInputData> SeedRiskInputDataAsync(
        TestApplicationFactory factory,
        Guid projectId,
        bool readyForAnalysis = true)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var riskInputData = new RiskInputData
        {
            ProjectId = projectId,
            ProjectType = ProjectType.Web,
            ProjectSize = ProjectSize.Large,
            IndustryDomain = "Retail / E-Commerce",
            BudgetRange = readyForAnalysis ? BudgetRange.From200KTo500K : BudgetRange.Under50K,
            TimelineDuration = readyForAnalysis ? TimelineDuration.From6To12Months : null,
            ResourceAvailability = ResourceAvailability.Adequate,
            TeamExperienceLevel = TeamExperienceLevel.Mixed,
            TechnologyComplexity = readyForAnalysis ? TechnologyComplexity.High : null,
            ExternalDependenciesCount = 5,
            ExternalDependenciesDescription = "Stripe, FedEx",
            AdditionalContext = "Legacy rewrite"
        };

        if (!readyForAnalysis)
        {
            riskInputData.TimelineDuration = null;
            riskInputData.TechnologyComplexity = null;
            riskInputData.ResourceAvailability = null;
            riskInputData.TeamExperienceLevel = null;
            riskInputData.ExternalDependenciesCount = null;
            riskInputData.ExternalDependenciesDescription = null;
        }

        dbContext.RiskInputData.Add(riskInputData);
        await dbContext.SaveChangesAsync();
        return riskInputData;
    }
}
