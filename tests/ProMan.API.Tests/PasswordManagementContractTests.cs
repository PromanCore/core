using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class PasswordManagementContractTests
{
    [Fact]
    public async Task ChangePassword_ShouldMatchContractAndRevokeRefreshTokens()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "change-password@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var changeResponse = await authorizedClient.PutAsync(
            "/api/auth/change-password",
            AuthTestHelpers.CreateJsonContent(new
            {
                currentPassword = "SecureP@ss123",
                newPassword = "NewSecure@Pass456",
                confirmNewPassword = "NewSecure@Pass456"
            }));

        changeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var changeJson = await AuthTestHelpers.ReadJsonAsync(changeResponse);
        changeJson["data"]!["message"]!.GetValue<string>()
            .Should().Be("Password changed successfully. Please log in again with your new password");

        var refreshResponse = await client.PostAsync("/api/auth/refresh", AuthTestHelpers.CreateJsonContent(new
        {
            refreshToken = session.RefreshToken
        }));
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var oldLoginResponse = await client.PostAsync("/api/auth/login", AuthTestHelpers.CreateJsonContent(new
        {
            email = "change-password@example.com",
            password = "SecureP@ss123"
        }));
        oldLoginResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var newLoginResponse = await client.PostAsync("/api/auth/login", AuthTestHelpers.CreateJsonContent(new
        {
            email = "change-password@example.com",
            password = "NewSecure@Pass456"
        }));
        newLoginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangePassword_WithMissingFields_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "missing-change@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync(
            "/api/auth/change-password",
            AuthTestHelpers.CreateJsonContent(new
            {
                currentPassword = "",
                newPassword = "",
                confirmNewPassword = ""
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("All fields are required: currentPassword, newPassword, confirmNewPassword");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task ChangePassword_WithMismatchedConfirmation_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "mismatch-change@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync(
            "/api/auth/change-password",
            AuthTestHelpers.CreateJsonContent(new
            {
                currentPassword = "SecureP@ss123",
                newPassword = "NewSecure@Pass456",
                confirmNewPassword = "NewSecure@Pass999"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("New password and confirmation do not match");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("confirmNewPassword");
    }

    [Fact]
    public async Task ChangePassword_WithSameAsCurrent_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "same-change@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync(
            "/api/auth/change-password",
            AuthTestHelpers.CreateJsonContent(new
            {
                currentPassword = "SecureP@ss123",
                newPassword = "SecureP@ss123",
                confirmNewPassword = "SecureP@ss123"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("New password must be different from your current password");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("newPassword");
    }

    [Fact]
    public async Task ChangePassword_WithWeakPassword_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "weak-change@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync(
            "/api/auth/change-password",
            AuthTestHelpers.CreateJsonContent(new
            {
                currentPassword = "SecureP@ss123",
                newPassword = "NoSpecial123",
                confirmNewPassword = "NoSpecial123"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Password does not meet strength requirements");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("newPassword");
    }

    [Fact]
    public async Task ChangePassword_WithIncorrectCurrentPassword_ShouldReturnContractUnauthorized()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var session = await AuthTestHelpers.RegisterAndLoginAsync(client, "wrong-current@example.com");

        var authorizedClient = AuthTestHelpers.CreateAuthorizedClient(factory, session.AccessToken);
        var response = await authorizedClient.PutAsync(
            "/api/auth/change-password",
            AuthTestHelpers.CreateJsonContent(new
            {
                currentPassword = "WrongP@ss123",
                newPassword = "NewSecure@Pass456",
                confirmNewPassword = "NewSecure@Pass456"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var json = await AuthTestHelpers.ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Current password is incorrect");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }
}
