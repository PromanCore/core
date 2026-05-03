using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class ProjectsContractTests
{
    [Fact]
    public async Task CreateProject_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "create-project@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.PostAsync("/api/projects", AuthTestHelpers.CreateJsonContent(new
        {
            projectName = "Predictive Route Optimizer",
            description = "AI-assisted route planning",
            projectType = "AI/ML",
            industryDomain = "Logistics",
            startDate = "2025-02-01",
            expectedEndDate = "2025-08-31"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["projectName"]!.GetValue<string>().Should().Be("Predictive Route Optimizer");
        json["data"]!["description"]!.GetValue<string>().Should().Be("AI-assisted route planning");
        json["data"]!["projectType"]!.GetValue<string>().Should().Be("AI/ML");
        json["data"]!["industryDomain"]!.GetValue<string>().Should().Be("Logistics");
        json["data"]!["startDate"]!.GetValue<string>().Should().Be("2025-02-01");
        json["data"]!["expectedEndDate"]!.GetValue<string>().Should().Be("2025-08-31");
        json["data"]!["status"]!.GetValue<string>().Should().Be("Active");
        json["data"]!["ownerId"]!.GetValue<string>().Should().Be(session.UserId.ToString());
        json["data"]!["teamMemberCount"]!.GetValue<int>().Should().Be(0);
        json["data"]!["createdAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["updatedAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task CreateProject_WithWhitespaceName_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "invalid-project@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.PostAsync("/api/projects", AuthTestHelpers.CreateJsonContent(new
        {
            projectName = "   "
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Project name is required");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("projectName");
    }

    [Fact]
    public async Task CreateProject_WithInvalidProjectType_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "invalid-project-type@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.PostAsync("/api/projects", AuthTestHelpers.CreateJsonContent(new
        {
            projectName = "Invalid Type Project",
            projectType = "Game"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Invalid project type. Allowed values: Web, Mobile, Desktop, API, Data, AI/ML, Embedded, Other");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("projectType");
    }

    [Fact]
    public async Task CreateProject_WithInvalidDates_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "invalid-project-dates@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.PostAsync("/api/projects", AuthTestHelpers.CreateJsonContent(new
        {
            projectName = "Invalid Dates Project",
            startDate = "2025-09-30",
            expectedEndDate = "2025-02-01"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Start date must be before expected end date");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("startDate");
    }

    [Fact]
    public async Task GetProjects_ShouldSupportFilteringSearchingAndPagination()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "list-projects@example.com");
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "other-owner@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        await SeedProjectAsync(factory, session.UserId, "E-Commerce Platform Redesign", ProjectStatus.Active, ProjectType.Web, "Retail", 7);
        await Task.Delay(20);
        await SeedProjectAsync(factory, session.UserId, "E-Commerce Mobile App", ProjectStatus.Active, ProjectType.Mobile, "Retail", 4);
        await Task.Delay(20);
        await SeedProjectAsync(factory, session.UserId, "Internal Data Warehouse", ProjectStatus.Completed, ProjectType.Data, "Operations", 3);
        await SeedProjectAsync(factory, otherSession.UserId, "E-Commerce Hidden Project", ProjectStatus.Active, ProjectType.Web, "Retail", 9);

        var response = await authorizedClient.GetAsync("/api/projects?page=1&pageSize=1&status=Active&search=commerce");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(1);
        json["data"]![0]!["projectName"]!.GetValue<string>().Should().Be("E-Commerce Mobile App");
        json["data"]![0]!["status"]!.GetValue<string>().Should().Be("Active");
        json["data"]![0]!["projectType"]!.GetValue<string>().Should().Be("Mobile");
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(2);
        json["meta"]!["page"]!.GetValue<int>().Should().Be(1);
        json["meta"]!["pageSize"]!.GetValue<int>().Should().Be(1);
        json["meta"]!["totalPages"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task GetProjects_WhenNoResults_ShouldReturnEmptyContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "empty-project-list@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.GetAsync("/api/projects?search=does-not-exist");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(0);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(0);
        json["meta"]!["page"]!.GetValue<int>().Should().Be(1);
        json["meta"]!["pageSize"]!.GetValue<int>().Should().Be(10);
        json["meta"]!["totalPages"]!.GetValue<int>().Should().Be(0);
    }

    [Fact]
    public async Task GetProjects_WithInvalidPageSize_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "invalid-page-size@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.GetAsync("/api/projects?pageSize=101");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Page size must be between 1 and 100");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetProjects_WithInvalidStatusFilter_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "invalid-status-filter@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.GetAsync("/api/projects?status=Paused");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Invalid status filter. Allowed values: Active, Completed, Archived");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetProjectDetails_ShouldReturnAggregatedContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "project-details@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId, "E-Commerce Platform Redesign", ProjectStatus.Active, ProjectType.Web, "Retail / E-Commerce", 7);
        await SeedAnalysisAndReportsAsync(factory, project.Id);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["project"]!["id"]!.GetValue<string>().Should().Be(project.Id.ToString());
        json["data"]!["project"]!["projectName"]!.GetValue<string>().Should().Be("E-Commerce Platform Redesign");
        json["data"]!["project"]!["status"]!.GetValue<string>().Should().Be("Active");
        json["data"]!["teamSummary"]!["memberCount"]!.GetValue<int>().Should().Be(7);
        json["data"]!["moduleStatuses"]!["teamOptimization"]!["status"]!.GetValue<string>().Should().Be("completed");
        json["data"]!["moduleStatuses"]!["teamOptimization"]!["latestAnalysisTimestamp"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["moduleStatuses"]!["riskAnalysis"]!["status"]!.GetValue<string>().Should().Be("completed");
        json["data"]!["moduleStatuses"]!["successPrediction"]!["status"]!.GetValue<string>().Should().Be("not_started");
        json["data"]!["moduleStatuses"]!["successPrediction"]!["latestAnalysisTimestamp"].Should().BeNull();
        json["data"]!["reportCount"]!.GetValue<int>().Should().Be(3);
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetProjectDetails_WhenProjectMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "missing-project@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var response = await authorizedClient.GetAsync($"/api/projects/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Project not found");
    }

    [Fact]
    public async Task GetProjectDetails_ForAnotherUsersProject_ShouldReturnForbidden()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "owner-details@example.com");
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "intruder-details@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, otherSession.AccessToken);

        var project = await SeedProjectAsync(factory, ownerSession.UserId, "Owner Project");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["code"]!.GetValue<int>().Should().Be(403);
    }

    [Fact]
    public async Task UpdateProject_ShouldApplyPartialUpdatesAndPreserveOtherFields()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "update-project@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId, "E-Commerce Platform Redesign", ProjectStatus.Active, ProjectType.Web, "Retail / E-Commerce", 7);

        var response = await authorizedClient.PutAsync($"/api/projects/{project.Id}", AuthTestHelpers.CreateJsonContent(new
        {
            description = "Updated description with new scope details",
            expectedEndDate = "2025-09-30"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["projectName"]!.GetValue<string>().Should().Be("E-Commerce Platform Redesign");
        json["data"]!["description"]!.GetValue<string>().Should().Be("Updated description with new scope details");
        json["data"]!["projectType"]!.GetValue<string>().Should().Be("Web");
        json["data"]!["industryDomain"]!.GetValue<string>().Should().Be("Retail / E-Commerce");
        json["data"]!["status"]!.GetValue<string>().Should().Be("Active");
        json["data"]!["teamMemberCount"]!.GetValue<int>().Should().Be(7);
        json["data"]!["expectedEndDate"]!.GetValue<string>().Should().Be("2025-09-30");
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task UpdateProject_WithArchiveStatus_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "archive-transition@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId, "Status Project");

        var response = await authorizedClient.PutAsync($"/api/projects/{project.Id}", AuthTestHelpers.CreateJsonContent(new
        {
            status = "Archived"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid status transition. Use the archive endpoint to archive a project");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("status");
    }

    [Fact]
    public async Task UpdateProject_WhenProjectArchived_ShouldRejectModification()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "archived-project@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId, "Archived Project", ProjectStatus.Archived);
        await MarkProjectArchivedAsync(factory, project.Id);

        var response = await authorizedClient.PutAsync($"/api/projects/{project.Id}", AuthTestHelpers.CreateJsonContent(new
        {
            description = "Attempted change"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Archived projects cannot be modified");
    }

    [Fact]
    public async Task UpdateProject_WithInvalidDates_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "invalid-update-dates@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(
            factory,
            session.UserId,
            "Date Validation Project",
            ProjectStatus.Active,
            ProjectType.Web,
            "Retail",
            0,
            startDate: new DateOnly(2025, 2, 1),
            expectedEndDate: new DateOnly(2025, 8, 31));

        var response = await authorizedClient.PutAsync($"/api/projects/{project.Id}", AuthTestHelpers.CreateJsonContent(new
        {
            expectedEndDate = "2025-01-01"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Start date must be before expected end date");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("startDate");
    }

    [Fact]
    public async Task ArchiveProject_ShouldMatchContract_AndPersistActivityLog()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "archive-project@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId, "Archive Candidate", teamMemberCount: 5);

        using var response = await authorizedClient.SendAsync(new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project.Id}/archive"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>().Should().Be("Project archived successfully");
        json["meta"]!.AsObject().Count.Should().Be(0);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persistedProject = await dbContext.Projects.FindAsync(project.Id);
        persistedProject.Should().NotBeNull();
        persistedProject!.Status.Should().Be(ProjectStatus.Archived);
        persistedProject.ArchivedAt.Should().NotBeNull();
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.ProjectArchived);
    }

    [Fact]
    public async Task ArchiveProject_WhenAlreadyArchived_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "already-archived@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId, "Already Archived", ProjectStatus.Archived);
        await MarkProjectArchivedAsync(factory, project.Id);

        using var response = await authorizedClient.SendAsync(new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project.Id}/archive"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Project is already archived");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task ArchiveProject_ForAnotherUsersProject_ShouldReturnForbidden()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "archive-owner@example.com");
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "archive-other@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, otherSession.AccessToken);

        var project = await SeedProjectAsync(factory, ownerSession.UserId, "Protected Archive Project");

        using var response = await authorizedClient.SendAsync(new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project.Id}/archive"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["code"]!.GetValue<int>().Should().Be(403);
    }

    [Fact]
    public async Task RestoreProject_ShouldMatchContract_AndPersistActivityLog()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "restore-project@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(
            factory,
            session.UserId,
            "E-Commerce Platform Redesign",
            ProjectStatus.Archived,
            ProjectType.Web,
            "Retail / E-Commerce",
            7,
            "Updated description with new scope details",
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 9, 30));
        await MarkProjectArchivedAsync(factory, project.Id);

        using var response = await authorizedClient.SendAsync(new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project.Id}/restore"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["id"]!.GetValue<string>().Should().Be(project.Id.ToString());
        json["data"]!["projectName"]!.GetValue<string>().Should().Be("E-Commerce Platform Redesign");
        json["data"]!["description"]!.GetValue<string>().Should().Be("Updated description with new scope details");
        json["data"]!["projectType"]!.GetValue<string>().Should().Be("Web");
        json["data"]!["industryDomain"]!.GetValue<string>().Should().Be("Retail / E-Commerce");
        json["data"]!["startDate"]!.GetValue<string>().Should().Be("2025-02-01");
        json["data"]!["expectedEndDate"]!.GetValue<string>().Should().Be("2025-09-30");
        json["data"]!["status"]!.GetValue<string>().Should().Be("Active");
        json["data"]!["ownerId"]!.GetValue<string>().Should().Be(session.UserId.ToString());
        json["data"]!["teamMemberCount"]!.GetValue<int>().Should().Be(7);
        json["data"]!["archivedAt"].Should().BeNull();
        json["data"]!["createdAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["updatedAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["meta"]!.AsObject().Count.Should().Be(0);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persistedProject = await dbContext.Projects.FindAsync(project.Id);
        persistedProject.Should().NotBeNull();
        persistedProject!.Status.Should().Be(ProjectStatus.Active);
        persistedProject.ArchivedAt.Should().BeNull();
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.ProjectRestored);
    }

    [Fact]
    public async Task RestoreProject_WhenProjectIsNotArchived_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "restore-active@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);

        var project = await SeedProjectAsync(factory, session.UserId, "Active Project", ProjectStatus.Active);

        using var response = await authorizedClient.SendAsync(new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project.Id}/restore"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Only archived projects can be restored");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task RestoreProject_ForAnotherUsersProject_ShouldReturnForbidden()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "restore-owner@example.com");
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "restore-other@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, otherSession.AccessToken);

        var project = await SeedProjectAsync(factory, ownerSession.UserId, "Protected Restore Project", ProjectStatus.Archived);
        await MarkProjectArchivedAsync(factory, project.Id);

        using var response = await authorizedClient.SendAsync(new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project.Id}/restore"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["code"]!.GetValue<int>().Should().Be(403);
    }

    private static async Task<Project> SeedProjectAsync(
        TestApplicationFactory factory,
        Guid ownerId,
        string projectName,
        ProjectStatus status = ProjectStatus.Active,
        ProjectType? projectType = null,
        string? industryDomain = null,
        int teamMemberCount = 0,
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
            Description = description,
            ProjectType = projectType,
            IndustryDomain = industryDomain,
            StartDate = startDate,
            ExpectedEndDate = expectedEndDate,
            Status = status,
            TeamMemberCount = teamMemberCount,
            ArchivedAt = status == ProjectStatus.Archived ? DateTime.UtcNow : null
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task SeedAnalysisAndReportsAsync(TestApplicationFactory factory, Guid projectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        dbContext.AnalysisResults.AddRange(
            new AnalysisResult
            {
                ProjectId = projectId,
                AnalysisType = AnalysisType.Team,
                Status = AnalysisStatus.Completed,
                Version = 1,
                ResultData = "{}"
            },
            new AnalysisResult
            {
                ProjectId = projectId,
                AnalysisType = AnalysisType.Risk,
                Status = AnalysisStatus.Completed,
                Version = 1,
                ResultData = "{}"
            });

        dbContext.Reports.AddRange(
            new Report
            {
                ProjectId = projectId,
                ReportType = ReportType.TeamOptimization,
                ReportContent = "Report 1",
                GeneratedAt = DateTime.UtcNow
            },
            new Report
            {
                ProjectId = projectId,
                ReportType = ReportType.RiskAnalysis,
                ReportContent = "Report 2",
                GeneratedAt = DateTime.UtcNow
            },
            new Report
            {
                ProjectId = projectId,
                ReportType = ReportType.FullProjectSummary,
                ReportContent = "Report 3",
                GeneratedAt = DateTime.UtcNow
            });

        await dbContext.SaveChangesAsync();
    }

    private static async Task MarkProjectArchivedAsync(TestApplicationFactory factory, Guid projectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = await dbContext.Projects.FindAsync(projectId);
        project.Should().NotBeNull();

        project!.Status = ProjectStatus.Archived;
        project.ArchivedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
    }
}
