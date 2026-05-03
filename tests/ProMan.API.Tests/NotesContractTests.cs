using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class NotesContractTests
{
    [Fact]
    public async Task AddFollowUpNote_ShouldMatchContract_AndLogActivity()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-add@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members/{member.Id}/notes",
            AuthTestHelpers.CreateJsonContent(new
            {
                title = "Sprint 3 Retrospective",
                content = "Alex demonstrated strong leadership during the sprint."
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["id"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["title"]!.GetValue<string>().Should().Be("Sprint 3 Retrospective");
        json["data"]!["content"]!.GetValue<string>().Should().Be("Alex demonstrated strong leadership during the sprint.");
        json["data"]!["createdAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["updatedAt"].Should().BeNull();
        json["meta"]!.AsObject().Count.Should().Be(0);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persistedNote = await dbContext.FollowUpNotes.SingleAsync(note => note.MemberId == member.Id);
        persistedNote.Title.Should().Be("Sprint 3 Retrospective");
        persistedNote.Content.Should().Be("Alex demonstrated strong leadership during the sprint.");
        await ActivityLogTestHelper.WaitForActivityLogAsync(
            factory,
            log => log.ProjectId == project.Id && log.ActivityType == ActivityType.NoteAdded);
    }

    [Fact]
    public async Task AddFollowUpNote_WithMissingContent_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-content@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members/{member.Id}/notes",
            AuthTestHelpers.CreateJsonContent(new
            {
                title = "Sprint 3 Retrospective",
                content = "   "
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Note content is required");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("content");
    }

    [Fact]
    public async Task AddFollowUpNote_WithContentTooLong_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-content-length@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members/{member.Id}/notes",
            AuthTestHelpers.CreateJsonContent(new
            {
                content = new string('a', 5001)
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Note content must not exceed 5000 characters");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("content");
    }

    [Fact]
    public async Task AddFollowUpNote_WithTitleTooLong_ShouldReturnValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-title-length@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members/{member.Id}/notes",
            AuthTestHelpers.CreateJsonContent(new
            {
                title = new string('a', 201),
                content = "Coaching note"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Note title must not exceed 200 characters");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("title");
    }

    [Fact]
    public async Task AddFollowUpNote_WhenMemberMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-missing-member-post@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members/{Guid.NewGuid()}/notes",
            AuthTestHelpers.CreateJsonContent(new
            {
                content = "Coaching note"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task AddFollowUpNote_OnArchivedProject_ShouldReturnBadRequest()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-archived@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId, status: ProjectStatus.Archived, archivedAt: DateTime.UtcNow);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{project.Id}/members/{member.Id}/notes",
            AuthTestHelpers.CreateJsonContent(new
            {
                content = "Coaching note"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Archived projects cannot be modified");
    }

    [Fact]
    public async Task AddFollowUpNote_ForAnotherUsersProject_ShouldReturnForbidden()
    {
        await using var factory = new TestApplicationFactory();
        var ownerClient = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(ownerClient, "notes-owner-post@example.com");
        var ownerProject = await SeedProjectAsync(factory, ownerSession.UserId);
        var member = await SeedTeamMemberAsync(factory, ownerProject.Id, "Alex Chen");

        var otherClient = factory.CreateClient();
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(otherClient, "notes-other-post@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, otherSession.AccessToken);

        var response = await authorizedClient.PostAsync(
            $"/api/projects/{ownerProject.Id}/members/{member.Id}/notes",
            AuthTestHelpers.CreateJsonContent(new
            {
                content = "Coaching note"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetNoteHistory_ShouldReturnNewestFirst_WithTotalCount()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-history@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");
        await SeedNotesAsync(factory, member.Id);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{member.Id}/notes");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(2);
        json["data"]![0]!["title"]!.GetValue<string>().Should().Be("Newest Note");
        json["data"]![0]!["updatedAt"].Should().BeNull();
        json["data"]![1]!["title"]!.GetValue<string>().Should().Be("Older Note");
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task GetNoteHistory_WhenNoNotes_ShouldReturnEmptyArray()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-empty@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{member.Id}/notes");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!.AsArray().Count.Should().Be(0);
        json["meta"]!["totalCount"]!.GetValue<int>().Should().Be(0);
    }

    [Fact]
    public async Task GetNoteHistory_ForMemberFromAnotherProject_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-member-mismatch@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var otherProject = await SeedProjectAsync(factory, session.UserId, projectName: "Project Nova");
        var otherProjectMember = await SeedTeamMemberAsync(factory, otherProject.Id, "Maya Patel");

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{otherProjectMember.Id}/notes");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
    }

    [Fact]
    public async Task GetNoteHistory_WhenMemberMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-missing-member-get@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.GetAsync($"/api/projects/{project.Id}/members/{Guid.NewGuid()}/notes");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetNoteHistory_ForAnotherUsersProject_ShouldReturnForbidden()
    {
        await using var factory = new TestApplicationFactory();
        var ownerClient = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(ownerClient, "notes-owner-get@example.com");
        var ownerProject = await SeedProjectAsync(factory, ownerSession.UserId);
        var member = await SeedTeamMemberAsync(factory, ownerProject.Id, "Alex Chen");

        var otherClient = factory.CreateClient();
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(otherClient, "notes-other-get@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, otherSession.AccessToken);

        var response = await authorizedClient.GetAsync($"/api/projects/{ownerProject.Id}/members/{member.Id}/notes");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteFollowUpNote_ShouldRemoveNote()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-delete@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");
        var note = await SeedSingleNoteAsync(factory, member.Id, "Sprint 3 Retrospective", "Alex demonstrated strong leadership during the sprint.");

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/members/{member.Id}/notes/{note.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>().Should().Be("Note deleted successfully");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await dbContext.FollowUpNotes.FindAsync(note.Id)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteFollowUpNote_WhenNoteDoesNotExist_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-delete-missing@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/members/{member.Id}/notes/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Note not found");
    }

    [Fact]
    public async Task DeleteFollowUpNote_WhenMemberMissing_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-delete-missing-member@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/members/{Guid.NewGuid()}/notes/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Team member not found in this project");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteFollowUpNote_ForDifferentMember_ShouldReturnNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "notes-other-member@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var project = await SeedProjectAsync(factory, session.UserId);
        var member = await SeedTeamMemberAsync(factory, project.Id, "Alex Chen");
        var otherMember = await SeedTeamMemberAsync(factory, project.Id, "Maya Patel");
        var note = await SeedSingleNoteAsync(factory, member.Id, "Sprint 3 Retrospective", "Alex demonstrated strong leadership during the sprint.");

        var response = await authorizedClient.DeleteAsync($"/api/projects/{project.Id}/members/{otherMember.Id}/notes/{note.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Note not found");
    }

    [Fact]
    public async Task DeleteFollowUpNote_ForAnotherUsersProject_ShouldReturnForbidden()
    {
        await using var factory = new TestApplicationFactory();
        var ownerClient = factory.CreateClient();
        var ownerSession = await AuthTestHelpers.RegisterAndLoginAsync(ownerClient, "notes-owner-delete@example.com");
        var ownerProject = await SeedProjectAsync(factory, ownerSession.UserId);
        var member = await SeedTeamMemberAsync(factory, ownerProject.Id, "Alex Chen");
        var note = await SeedSingleNoteAsync(factory, member.Id, "Sprint 3 Retrospective", "Alex demonstrated strong leadership during the sprint.");

        var otherClient = factory.CreateClient();
        var otherSession = await AuthTestHelpers.RegisterAndLoginAsync(otherClient, "notes-other-delete@example.com");
        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, otherSession.AccessToken);

        var response = await authorizedClient.DeleteAsync($"/api/projects/{ownerProject.Id}/members/{member.Id}/notes/{note.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<Project> SeedProjectAsync(
        TestApplicationFactory factory,
        Guid ownerId,
        string projectName = "Project Atlas",
        ProjectStatus status = ProjectStatus.Active,
        DateTime? archivedAt = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = projectName,
            Status = status,
            ArchivedAt = archivedAt
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync();
        return project;
    }

    private static async Task<TeamMember> SeedTeamMemberAsync(
        TestApplicationFactory factory,
        Guid projectId,
        string name)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var member = new TeamMember
        {
            ProjectId = projectId,
            Name = name
        };

        dbContext.TeamMembers.Add(member);
        await dbContext.SaveChangesAsync();
        return member;
    }

    private static async Task SeedNotesAsync(TestApplicationFactory factory, Guid memberId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var olderNote = new FollowUpNote
        {
            MemberId = memberId,
            Title = "Older Note",
            Content = "Older content"
        };
        var newerNote = new FollowUpNote
        {
            MemberId = memberId,
            Title = "Newest Note",
            Content = "Newest content"
        };

        dbContext.FollowUpNotes.AddRange(olderNote, newerNote);
        await dbContext.SaveChangesAsync();

        olderNote.CreatedAt = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        newerNote.CreatedAt = new DateTime(2026, 1, 11, 10, 0, 0, DateTimeKind.Utc);
        await dbContext.SaveChangesAsync();
    }

    private static async Task<FollowUpNote> SeedSingleNoteAsync(
        TestApplicationFactory factory,
        Guid memberId,
        string title,
        string content)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var note = new FollowUpNote
        {
            MemberId = memberId,
            Title = title,
            Content = content
        };

        dbContext.FollowUpNotes.Add(note);
        await dbContext.SaveChangesAsync();
        return note;
    }
}
