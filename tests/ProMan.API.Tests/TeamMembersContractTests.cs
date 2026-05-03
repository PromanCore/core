using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class TeamMembersContractTests
{
    [Fact]
    public async Task AddTeamMember_ShouldMatchContract_AndIncrementProjectCounter()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-add@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members",
            AuthTestHelpers.CreateJsonContent(new
            {
                name = "Alex Chen",
                role = "Backend Developer",
                experienceLevel = "Senior",
                skills = new[]
                {
                    new { skillName = "Java", proficiencyLevel = "Expert" },
                    new { skillName = "Spring Boot", proficiencyLevel = "Advanced" },
                    new { skillName = "PostgreSQL", proficiencyLevel = "Advanced" },
                    new { skillName = "Docker", proficiencyLevel = "Intermediate" }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["id"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["name"]!.GetValue<string>().Should().Be("Alex Chen");
        json["data"]!["role"]!.GetValue<string>().Should().Be("Backend Developer");
        json["data"]!["experienceLevel"]!.GetValue<string>().Should().Be("Senior");
        json["data"]!["skills"]!.AsArray().Count.Should().Be(4);
        json["data"]!["createdAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["updatedAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["meta"]!.AsObject().Count.Should().Be(0);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persistedProject = await dbContext.Projects.FindAsync(project.Id);
        persistedProject!.TeamMemberCount.Should().Be(1);
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.TeamMemberAdded);
    }

    [Fact]
    public async Task AddTeamMember_WithDuplicateSkills_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-duplicate@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members",
            AuthTestHelpers.CreateJsonContent(new
            {
                name = "Alex Chen",
                skills = new[]
                {
                    new { skillName = "Java", proficiencyLevel = "Expert" },
                    new { skillName = "java", proficiencyLevel = "Advanced" }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Duplicate skill names are not allowed for the same member");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("skills");
    }

    [Fact]
    public async Task AddTeamMember_WithNoSkills_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-no-skills@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members",
            AuthTestHelpers.CreateJsonContent(new
            {
                name = "Alex Chen",
                skills = Array.Empty<object>()
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("At least one skill is required");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("skills");
    }

    [Fact]
    public async Task AddTeamMember_WithInvalidExperienceLevel_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-invalid-experience@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members",
            AuthTestHelpers.CreateJsonContent(new
            {
                name = "Alex Chen",
                experienceLevel = "Principal",
                skills = new[]
                {
                    new { skillName = "Java", proficiencyLevel = "Expert" }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Invalid experience level. Allowed values: Junior, Mid, Senior, Lead");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("experienceLevel");
    }

    [Fact]
    public async Task AddTeamMember_WithInvalidProficiencyLevel_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-invalid-proficiency@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members",
            AuthTestHelpers.CreateJsonContent(new
            {
                name = "Alex Chen",
                skills = new[]
                {
                    new { skillName = "Java", proficiencyLevel = "Guru" }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("Invalid proficiency level. Allowed values: Beginner, Intermediate, Advanced, Expert");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("skills[0].proficiencyLevel");
    }

    [Fact]
    public async Task AddTeamMember_OnArchivedProject_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-add-archived@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, status: ProjectStatus.Archived, archivedAt: DateTime.UtcNow);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members",
            AuthTestHelpers.CreateJsonContent(new
            {
                name = "Alex Chen",
                skills = new[]
                {
                    new { skillName = "Java", proficiencyLevel = "Expert" }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Archived projects cannot be modified");
    }

    [Fact]
    public async Task GetTeamMembers_ForAnotherUsersProject_ShouldReturnForbidden()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-list-owner@example.com");
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-list-other@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, otherSession.AccessToken);
        var project = await SeedProjectAsync(factory, ownerSession.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["code"]!.GetValue<int>().Should().Be(403);
    }

    [Fact]
    public async Task GetTeamMembers_ShouldReturnSummaryList_WithTotalCount()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-list@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert),
            ("Docker", ProficiencyLevel.Intermediate)
        ]);
        await SeedTeamMemberAsync(factory, project.Id, "Maya Patel", "Frontend Developer", ExperienceLevel.Mid,
        [
            ("React", ProficiencyLevel.Expert),
            ("TypeScript", ProficiencyLevel.Advanced),
            ("Cypress", ProficiencyLevel.Intermediate)
        ]);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(2);
        json["data"]![0]!["skillsCount"]!.GetValue<int>().Should().BeGreaterThan(0);
        json["data"]![0]!.AsObject().ContainsKey("skills").Should().BeFalse();
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task GetTeamMembers_WhenNoMembers_ShouldReturnEmptyArray()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-empty@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(0);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(0);
    }

    [Fact]
    public async Task GetTeamMemberDetails_ShouldIncludeSkills_Notes_AndLatestAnalysis()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-details@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert),
            ("Docker", ProficiencyLevel.Intermediate)
        ]);
        await SeedMemberNotesAndAnalysisAsync(factory, project.Id, member.Id);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{member.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["name"]!.GetValue<string>().Should().Be("Alex Chen");
        json["data"]!["skills"]!.AsArray().Count.Should().Be(2);
        json["data"]!["followUpNotes"]!.AsArray().Count.Should().Be(2);
        json["data"]!["followUpNotes"]![0]!["title"]!.GetValue<string>().Should().Be("Newest Note");
        json["data"]!["latestAnalysis"]!["version"]!.GetValue<int>().Should().Be(2);
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetTeamMemberDetails_WhenMemberMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-details-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task UpdateTeamMember_WithSkills_ShouldReplaceExistingSkills()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-update-skills@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert),
            ("Docker", ProficiencyLevel.Intermediate)
        ]);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/members/{member.Id}",
            AuthTestHelpers.CreateJsonContent(new
            {
                experienceLevel = "Lead",
                skills = new[]
                {
                    new { skillName = "Java", proficiencyLevel = "Expert" },
                    new { skillName = "Kubernetes", proficiencyLevel = "Intermediate" }
                }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["experienceLevel"]!.GetValue<string>().Should().Be("Lead");
        json["data"]!["skills"]!.AsArray().Count.Should().Be(2);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persistedSkills = await dbContext.Skills
            .Where(skill => skill.MemberId == member.Id)
            .OrderBy(skill => skill.SkillName)
            .Select(skill => skill.SkillName)
            .ToArrayAsync();
        persistedSkills.Should().BeEquivalentTo(["Java", "Kubernetes"]);
    }

    [Fact]
    public async Task UpdateTeamMember_WithoutSkills_ShouldPreserveExistingSkills()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-update-preserve@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen", "Backend Developer", ExperienceLevel.Senior,
        [
            ("Java", ProficiencyLevel.Expert),
            ("Docker", ProficiencyLevel.Intermediate)
        ]);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/members/{member.Id}",
            AuthTestHelpers.CreateJsonContent(new
            {
                role = "Principal Engineer"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["role"]!.GetValue<string>().Should().Be("Principal Engineer");
        json["data"]!["skills"]!.AsArray().Count.Should().Be(2);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persistedSkillCount = await dbContext.Skills.CountAsync(skill => skill.MemberId == member.Id);
        persistedSkillCount.Should().Be(2);
    }

    [Fact]
    public async Task UpdateTeamMember_WithNoFields_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-update-empty@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/members/{member.Id}",
            AuthTestHelpers.CreateJsonContent(new { }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("At least one field must be provided for update");
    }

    [Fact]
    public async Task UpdateTeamMember_WhenMemberMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-update-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PutAsync(
            $"/api/projects/{project.Id}/members/{Guid.NewGuid()}",
            AuthTestHelpers.CreateJsonContent(new
            {
                role = "Principal Engineer"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task RemoveTeamMember_ShouldDeleteMember_AndRelatedData()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-remove@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, teamMemberCount: 1);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");
        await SeedMemberDependenciesForDeleteAsync(factory, project.Id, member.Id);

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/members/{member.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>().Should().Be("Team member removed successfully");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persistedProject = await dbContext.Projects.FindAsync(project.Id);
        persistedProject!.TeamMemberCount.Should().Be(0);
        (await dbContext.TeamMembers.FindAsync(member.Id)).Should().BeNull();
        (await dbContext.Skills.CountAsync(skill => skill.MemberId == member.Id)).Should().Be(0);
        (await dbContext.FollowUpNotes.CountAsync(note => note.MemberId == member.Id)).Should().Be(0);
        (await dbContext.AnalysisResults.CountAsync(result => result.MemberId == member.Id)).Should().Be(0);
        var report = await dbContext.Reports.SingleAsync(savedReport => savedReport.ProjectId == project.Id);
        report.MemberId.Should().BeNull();
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.TeamMemberRemoved);
    }

    [Fact]
    public async Task RemoveTeamMember_OnArchivedProject_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-remove-archived@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, status: ProjectStatus.Archived, archivedAt: DateTime.UtcNow, teamMemberCount: 1);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/members/{member.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Cannot remove members from an archived project");
    }

    [Fact]
    public async Task RemoveTeamMember_WhenMemberMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "team-remove-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/members/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    private static async Task<Project> SeedProjectAsync(
        TestApplicationFactory factory,
        Guid ownerId,
        string projectName = "Project Atlas",
        ProjectStatus status = ProjectStatus.Active,
        DateTime? archivedAt = null,
        int teamMemberCount = 0)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = projectName,
            Status = status,
            ArchivedAt = archivedAt,
            TeamMemberCount = teamMemberCount
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task<TeamMember> SeedTeamMemberAsync(
        TestApplicationFactory factory,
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

    private static async Task SeedMemberNotesAndAnalysisAsync(TestApplicationFactory factory, Guid projectId, Guid memberId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        dbContext.FollowUpNotes.AddRange(
            new FollowUpNote
            {
                MemberId = memberId,
                Title = "Older Note",
                Content = "Older content"
            },
            new FollowUpNote
            {
                MemberId = memberId,
                Title = "Newest Note",
                Content = "Newest content"
            });

        dbContext.AnalysisResults.AddRange(
            new AnalysisResult
            {
                ProjectId = projectId,
                MemberId = memberId,
                AnalysisType = AnalysisType.Individual,
                Status = AnalysisStatus.Completed,
                Version = 1,
                ResultData = "{}",
                UpdatedAt = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc)
            },
            new AnalysisResult
            {
                ProjectId = projectId,
                MemberId = memberId,
                AnalysisType = AnalysisType.Individual,
                Status = AnalysisStatus.Completed,
                Version = 2,
                ResultData = "{}",
                UpdatedAt = new DateTime(2026, 1, 11, 10, 0, 0, DateTimeKind.Utc)
            });

        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedMemberDependenciesForDeleteAsync(TestApplicationFactory factory, Guid projectId, Guid memberId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        dbContext.Skills.Add(new Skill
        {
            MemberId = memberId,
            SkillName = "Java",
            ProficiencyLevel = ProficiencyLevel.Expert
        });
        dbContext.FollowUpNotes.Add(new FollowUpNote
        {
            MemberId = memberId,
            Title = "Follow up",
            Content = "Content"
        });
        dbContext.AnalysisResults.Add(new AnalysisResult
        {
            ProjectId = projectId,
            MemberId = memberId,
            AnalysisType = AnalysisType.Individual,
            Status = AnalysisStatus.Completed,
            Version = 1,
            ResultData = "{}"
        });
        dbContext.Reports.Add(new Report
        {
            ProjectId = projectId,
            MemberId = memberId,
            ReportType = ReportType.IndividualMember,
            ReportContent = "Report content",
            GeneratedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync();
    }
}
