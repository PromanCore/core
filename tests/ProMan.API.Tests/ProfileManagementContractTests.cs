using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class ProfileManagementContractTests
{
    [Fact]
    public async Task GetProfile_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "profile@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.GetAsync("/api/auth/profile");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["id"]!.GetValue<string>().Should().Be(session.UserId.ToString());
        json["data"]!["fullName"]!.GetValue<string>().Should().Be("Sarah Johnson");
        json["data"]!["email"]!.GetValue<string>().Should().Be("profile@example.com");
        json["data"]!["createdAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["updatedAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task GetProfile_WhenUserRecordMissing_ShouldReturnContractNotFound()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "missing-profile@example.com");

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = await dbContext.Users.SingleAsync(userRecord => userRecord.Id == session.UserId);
            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync();
        }

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.GetAsync("/api/auth/profile");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("User profile not found");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task UpdateProfile_ShouldUpdateOnlyProvidedFields()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "update-profile@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync("/api/auth/profile", AuthTestHelpers.CreateJsonContent(new
        {
            fullName = "Sarah M. Johnson"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["data"]!["fullName"]!.GetValue<string>().Should().Be("Sarah M. Johnson");
        json["data"]!["email"]!.GetValue<string>().Should().Be("update-profile@example.com");
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task UpdateProfile_WithNoFields_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "empty-update@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync("/api/auth/profile", AuthTestHelpers.CreateJsonContent(new
        {
            fullName = "",
            email = ""
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("At least one field must be provided for update");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task UpdateProfile_WithInvalidEmail_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "invalid-update@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync("/api/auth/profile", AuthTestHelpers.CreateJsonContent(new
        {
            email = "not-an-email"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Please provide a valid email address");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("email");
    }

    [Fact]
    public async Task UpdateProfile_WithDuplicateEmail_ShouldReturnContractConflict()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        await AuthTestHelpers.RegisterAndLoginAsync(client, "first-profile@example.com");
        var secondSession = await AuthTestHelpers.RegisterAndLoginAsync(client, "second-profile@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, secondSession.AccessToken);
        var response = await authorizedClient.PutAsync("/api/auth/profile", AuthTestHelpers.CreateJsonContent(new
        {
            email = "first-profile@example.com"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("This email is already in use");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("email");
    }
}
