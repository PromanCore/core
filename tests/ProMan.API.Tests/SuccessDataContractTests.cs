using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class SuccessDataContractTests
{
    [Fact]
    public async Task EnterSuccessData_ShouldCreateRecord_WithKpisAndAvailabilityFlags_AndLogActivity()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-enter@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id);
        await SeedCompletedRiskAnalysisAsync(factory, project.Id);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    projectGoalsClarity = 8,
                    requirementsStability = 6,
                    stakeholderInvolvement = "High"
                },
                executionReadiness = new
                {
                    teamCapabilityAlignment = 7,
                    toolTechnologyReadiness = 7,
                    riskMitigationPlanning = "Moderate"
                },
                performanceMetrics = new
                {
                    historicalPerformance = "Good",
                    expectedKPIs = new[]
                    {
                        new { kpiName = "Page Load Time", targetValue = "2", unit = "seconds" },
                        new { kpiName = "Uptime SLA", targetValue = "99.9", unit = "percent" },
                        new { kpiName = "Daily Order Capacity", targetValue = "15000", unit = "orders" }
                    },
                    qualityBenchmarks = 8
                },
                additionalContext = "The team has delivered similar projects before."
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["planningIndicators"]!["projectGoalsClarity"]!.GetValue<int>().Should().Be(8);
        json["data"]!["planningIndicators"]!["requirementsStability"]!.GetValue<int>().Should().Be(6);
        json["data"]!["executionReadiness"]!["teamCapabilityAlignment"]!.GetValue<int>().Should().Be(7);
        json["data"]!["performanceMetrics"]!["expectedKPIs"]!.AsArray().Count.Should().Be(3);
        json["meta"]!["teamDataAvailable"]!.GetValue<bool>().Should().BeTrue();
        json["meta"]!["riskAnalysisAvailable"]!.GetValue<bool>().Should().BeTrue();

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.SuccessInputData.Should().Contain(data =>
            data.ProjectId == project.Id
            && data.ProjectGoalsClarity == 8
            && data.RequirementsStability == 6);
        dbContext.ExpectedKPIs.Should().Contain(kpi => kpi.KpiName == "Page Load Time");
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.SuccessDataEntered);
    }

    [Fact]
    public async Task EnterSuccessData_WhenDataAlreadyExists_ShouldReturnExistingRecordWithFlags()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-existing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id);
        await SeedCompletedRiskAnalysisAsync(factory, project.Id);
        var successData = await SeedSuccessInputDataAsync(factory, project.Id);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    projectGoalsClarity = 8,
                    requirementsStability = 6
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["id"]!.GetValue<string>().Should().Be(successData.Id.ToString());
        json["meta"]!["existingDataFound"]!.GetValue<bool>().Should().BeTrue();
        json["meta"]!["teamDataAvailable"]!.GetValue<bool>().Should().BeTrue();
        json["meta"]!["riskAnalysisAvailable"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task EnterSuccessData_WithoutRequiredPlanningIndicators_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-required@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new { }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Project goals clarity and requirements stability are required");
        json["error"]!["details"]!.AsArray().Select(detail => detail!["field"]!.GetValue<string>())
            .Should().BeEquivalentTo([
                "planningIndicators.projectGoalsClarity",
                "planningIndicators.requirementsStability"
            ]);
    }

    [Fact]
    public async Task EnterSuccessData_WithInvalidScale_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-invalid-scale@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    projectGoalsClarity = 11,
                    requirementsStability = 6
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid field values");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("planningIndicators.projectGoalsClarity");
        json["error"]!["details"]![0]!["message"]!.GetValue<string>()
            .Should().Be("projectGoalsClarity must be an integer between 1 and 10");
    }

    [Fact]
    public async Task EnterSuccessData_WithTooManyKpis_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-too-many-kpis@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var kpis = Enumerable.Range(1, 21)
            .Select(index => new { kpiName = $"KPI {index}", targetValue = "10", unit = "points" })
            .ToArray();

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    projectGoalsClarity = 8,
                    requirementsStability = 6
                },
                performanceMetrics = new
                {
                    expectedKPIs = kpis
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Maximum 20 KPIs are allowed");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("performanceMetrics.expectedKPIs");
    }

    [Fact]
    public async Task EnterSuccessData_WithMissingKpiName_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-missing-kpi-name@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    projectGoalsClarity = 8,
                    requirementsStability = 6
                },
                performanceMetrics = new
                {
                    expectedKPIs = new object[]
                    {
                        new { kpiName = "Cycle Time", targetValue = "3", unit = "days" },
                        new { kpiName = " ", targetValue = "99", unit = "percent" }
                    }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Each KPI must have a name");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("performanceMetrics.expectedKPIs[1].kpiName");
    }

    [Fact]
    public async Task EnterSuccessData_OnArchivedProject_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-archived@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, status: ProjectStatus.Archived, archivedAt: DateTime.UtcNow);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    projectGoalsClarity = 8,
                    requirementsStability = 6
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Archived projects cannot be modified");
    }

    [Fact]
    public async Task UpdateSuccessData_ShouldMergeScalars_ReplaceKpis_AndReturnFlags()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-update@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id);
        await SeedCompletedRiskAnalysisAsync(factory, project.Id);
        await SeedSuccessInputDataAsync(factory, project.Id, kpiNames: ["Page Load Time", "Uptime SLA"]);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    requirementsStability = 7
                },
                executionReadiness = new
                {
                    riskMitigationPlanning = "Comprehensive"
                },
                performanceMetrics = new
                {
                    expectedKPIs = new[]
                    {
                        new { kpiName = "Conversion Rate", targetValue = "3.5", unit = "percent" }
                    }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["planningIndicators"]!["projectGoalsClarity"]!.GetValue<int>().Should().Be(8);
        json["data"]!["planningIndicators"]!["requirementsStability"]!.GetValue<int>().Should().Be(7);
        json["data"]!["executionReadiness"]!["riskMitigationPlanning"]!.GetValue<string>().Should().Be("Comprehensive");
        json["data"]!["performanceMetrics"]!["expectedKPIs"]!.AsArray().Count.Should().Be(1);
        json["data"]!["performanceMetrics"]!["expectedKPIs"]![0]!["kpiName"]!.GetValue<string>().Should().Be("Conversion Rate");
        json["meta"]!["teamDataAvailable"]!.GetValue<bool>().Should().BeTrue();
        json["meta"]!["riskAnalysisAvailable"]!.GetValue<bool>().Should().BeTrue();

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.ExpectedKPIs.Should().Contain(kpi => kpi.KpiName == "Conversion Rate");
        dbContext.ExpectedKPIs.Should().NotContain(kpi => kpi.KpiName == "Page Load Time");
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.SuccessDataUpdated);
    }

    [Fact]
    public async Task UpdateSuccessData_WithoutExpectedKpis_ShouldPreserveExistingKpis()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-update-preserve-kpis@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedSuccessInputDataAsync(factory, project.Id, kpiNames: ["Page Load Time", "Uptime SLA"]);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                performanceMetrics = new
                {
                    qualityBenchmarks = 9
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["performanceMetrics"]!["qualityBenchmarks"]!.GetValue<int>().Should().Be(9);
        json["data"]!["performanceMetrics"]!["expectedKPIs"]!.AsArray().Count.Should().Be(2);
    }

    [Fact]
    public async Task UpdateSuccessData_WithoutAnyFields_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-update-empty@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedSuccessInputDataAsync(factory, project.Id);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new { }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("At least one field must be provided for update");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task UpdateSuccessData_WhenNoDataExists_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-update-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/success/data",
            AuthTestHelpers.CreateJsonContent(new
            {
                planningIndicators = new
                {
                    projectGoalsClarity = 9
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("No success prediction data found for this project. Please enter data first");
    }

    [Fact]
    public async Task GetSuccessInputData_WhenDataExistsAndReady_ShouldReturnReadyTrueWithFlags()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-get-ready@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id);
        await SeedCompletedRiskAnalysisAsync(factory, project.Id);
        await SeedSuccessInputDataAsync(factory, project.Id);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/data");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["planningIndicators"]!["projectGoalsClarity"]!.GetValue<int>().Should().Be(8);
        json["meta"]!["readyForPrediction"]!.GetValue<bool>().Should().BeTrue();
        json["meta"]!["teamDataAvailable"]!.GetValue<bool>().Should().BeTrue();
        json["meta"]!["riskAnalysisAvailable"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task GetSuccessInputData_WhenNoDataExists_ShouldReturnNullDataAndFlags()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "success-get-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/success/data");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"].Should().BeNull();
        json["meta"]!["readyForPrediction"]!.GetValue<bool>().Should().BeFalse();
        json["meta"]!["teamDataAvailable"]!.GetValue<bool>().Should().BeTrue();
        json["meta"]!["riskAnalysisAvailable"]!.GetValue<bool>().Should().BeFalse();
    }

    private static async Task<Project> SeedProjectAsync(
        TestApplicationFactory factory,
        Guid ownerId,
        ProjectStatus status = ProjectStatus.Active,
        DateTime? archivedAt = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = "Success Project",
            ProjectType = ProjectType.Web,
            IndustryDomain = "Retail",
            Status = status,
            ArchivedAt = archivedAt
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task SeedTeamMemberAsync(TestApplicationFactory factory, Guid projectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.TeamMembers.Add(new TeamMember
        {
            ProjectId = projectId,
            Name = "Alex Chen",
            Skills =
            [
                new Skill
                {
                    SkillName = "Java",
                    ProficiencyLevel = ProficiencyLevel.Expert
                }
            ]
        });

        var project = await dbContext.Projects.FirstAsync(p => p.Id == projectId);
        project.TeamMemberCount++;
        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedCompletedRiskAnalysisAsync(TestApplicationFactory factory, Guid projectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.AnalysisResults.Add(new AnalysisResult
        {
            ProjectId = projectId,
            AnalysisType = AnalysisType.Risk,
            Status = AnalysisStatus.Completed,
            Version = 1,
            ResultData = "{\"overallRiskHealthScore\":42,\"identifiedRisks\":[{\"riskName\":\"Test\"}]}"
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task<SuccessInputData> SeedSuccessInputDataAsync(
        TestApplicationFactory factory,
        Guid projectId,
        IEnumerable<string>? kpiNames = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var successInputData = new SuccessInputData
        {
            ProjectId = projectId,
            ProjectGoalsClarity = 8,
            RequirementsStability = 6,
            StakeholderInvolvement = StakeholderInvolvement.High,
            TeamCapabilityAlignment = 7,
            ToolTechnologyReadiness = 7,
            RiskMitigationPlanning = RiskMitigationPlanning.Moderate,
            HistoricalPerformance = HistoricalPerformance.Good,
            QualityBenchmarks = 8,
            AdditionalContext = "Context",
            ExpectedKPIs = (kpiNames ?? ["Page Load Time"])
                .Select(name => new ExpectedKPI
                {
                    KpiName = name,
                    TargetValue = "1",
                    Unit = "unit"
                })
                .ToList()
        };

        dbContext.SuccessInputData.Add(successInputData);
        await dbContext.SaveChangesAsync();
        return successInputData;
    }
}
