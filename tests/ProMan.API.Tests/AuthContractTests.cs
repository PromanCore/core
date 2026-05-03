using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;

namespace ProMan.API.Tests;

public class AuthContractTests
{
    [Fact]
    public async Task Register_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var payload = new
        {
            fullName = "Sarah Johnson",
            email = "sarah.johnson@example.com",
            password = "SecureP@ss123",
            confirmPassword = "SecureP@ss123"
        };

        var response = await client.PostAsync("/api/auth/register", CreateJsonContent(payload));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await ReadJsonAsync(response);
        json["data"]!["fullName"]!.GetValue<string>().Should().Be("Sarah Johnson");
        json["data"]!["email"]!.GetValue<string>().Should().Be("sarah.johnson@example.com");
        json["data"]!["createdAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["meta"].Should().NotBeNull();
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task Register_WithMissingFields_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var payload = new
        {
            fullName = "",
            email = "",
            password = "",
            confirmPassword = ""
        };

        var response = await client.PostAsync("/api/auth/register", CreateJsonContent(payload));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await ReadJsonAsync(response);
        json["error"]!["code"]!.GetValue<int>().Should().Be(400);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be("All fields are required: fullName, email, password, confirmPassword");
        json["error"]!["details"]!.AsArray().Count.Should().Be(4);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ShouldReturnConflictContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "duplicate@example.com";

        await RegisterAsync(client, email);

        var response = await client.PostAsync("/api/auth/register", CreateJsonContent(new
        {
            fullName = "Another User",
            email,
            password = "SecureP@ss123",
            confirmPassword = "SecureP@ss123"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("An account with this email already exists");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("email");
    }

    [Fact]
    public async Task Login_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "login@example.com";

        await RegisterAsync(client, email);

        var response = await client.PostAsync("/api/auth/login", CreateJsonContent(new
        {
            email,
            password = "SecureP@ss123"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await ReadJsonAsync(response);
        json["data"]!["accessToken"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["refreshToken"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["accessTokenExpiresAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["user"]!["fullName"]!.GetValue<string>().Should().Be("Sarah Johnson");
        json["data"]!["user"]!["email"]!.GetValue<string>().Should().Be(email);
        json["data"]!["user"]!["createdAt"].Should().BeNull();
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task Login_WithMissingFields_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/login", CreateJsonContent(new
        {
            email = "",
            password = ""
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Email and password are required");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorizedContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/login", CreateJsonContent(new
        {
            email = "unknown@example.com",
            password = "SecureP@ss123"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Invalid email or password");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task Login_WithLockedAccount_ShouldReturnLockedContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        const string email = "locked@example.com";

        await RegisterAsync(client, email);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failedResponse = await client.PostAsync("/api/auth/login", CreateJsonContent(new
            {
                email,
                password = "WrongP@ss123"
            }));

            failedResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var response = await client.PostAsync("/api/auth/login", CreateJsonContent(new
        {
            email,
            password = "WrongP@ss123"
        }));

        response.StatusCode.Should().Be((HttpStatusCode)423);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>()
            .Should().Be(
                "Account temporarily locked due to multiple failed login attempts. Please try again after 15 minutes or reset your password");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task Refresh_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var auth = await RegisterAndLoginAsync(client);

        var response = await client.PostAsync("/api/auth/refresh", CreateJsonContent(new
        {
            refreshToken = auth.RefreshToken
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await ReadJsonAsync(response);
        json["data"]!["accessToken"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["refreshToken"]!.GetValue<string>().Should().NotBe(auth.RefreshToken);
        json["data"]!["accessTokenExpiresAt"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        json["data"]!["user"].Should().BeNull();
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task Refresh_WithMissingToken_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/auth/refresh", CreateJsonContent(new
        {
            refreshToken = ""
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Refresh token is required");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task Refresh_WithRevokedToken_ShouldReturnContractUnauthorizedError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var auth = await RegisterAndLoginAsync(client);

        var initialRefreshResponse = await client.PostAsync("/api/auth/refresh", CreateJsonContent(new
        {
            refreshToken = auth.RefreshToken
        }));

        initialRefreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var revokedResponse = await client.PostAsync("/api/auth/refresh", CreateJsonContent(new
        {
            refreshToken = auth.RefreshToken
        }));

        revokedResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var json = await ReadJsonAsync(revokedResponse);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Session invalidated. Please log in again");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task Logout_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.PostAsync("/api/auth/logout", CreateJsonContent(new
        {
            refreshToken = auth.RefreshToken
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>().Should().Be("Logged out successfully");
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task Logout_WithMissingToken_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.PostAsync("/api/auth/logout", CreateJsonContent(new
        {
            refreshToken = ""
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Refresh token is required");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task Logout_WithUnknownToken_ShouldRemainIdempotent()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.PostAsync("/api/auth/logout", CreateJsonContent(new
        {
            refreshToken = "not-a-real-token"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>().Should().Be("Logged out successfully");
    }

    [Fact]
    public async Task DeleteAccount_ShouldMatchContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.SendAsync(CreateDeleteRequest(new
        {
            password = "SecureP@ss123",
            confirmationPhrase = "DELETE MY ACCOUNT"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await ReadJsonAsync(response);
        json["data"]!["message"]!.GetValue<string>()
            .Should().Be("Your account and all associated data have been permanently deleted");
        json["meta"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteAccount_WithMissingFields_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.SendAsync(CreateDeleteRequest(new
        {
            password = "",
            confirmationPhrase = ""
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Password and confirmation phrase are required");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteAccount_WithWrongConfirmationPhrase_ShouldReturnContractValidationError()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.SendAsync(CreateDeleteRequest(new
        {
            password = "SecureP@ss123",
            confirmationPhrase = "DELETE ACCOUNT"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Please type 'DELETE MY ACCOUNT' to confirm");
        json["error"]!["details"]![0]!["field"]!.GetValue<string>().Should().Be("confirmationPhrase");
    }

    [Fact]
    public async Task DeleteAccount_WithIncorrectPassword_ShouldReturnUnauthorizedContract()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.SendAsync(CreateDeleteRequest(new
        {
            password = "WrongP@ss123",
            confirmationPhrase = "DELETE MY ACCOUNT"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var json = await ReadJsonAsync(response);
        json["error"]!["message"]!.GetValue<string>().Should().Be("Password is incorrect");
        json["error"]!["details"]!.AsArray().Count.Should().Be(0);
    }

    private static async Task RegisterAsync(HttpClient client, string email)
    {
        var response = await client.PostAsync("/api/auth/register", CreateJsonContent(new
        {
            fullName = "Sarah Johnson",
            email,
            password = "SecureP@ss123",
            confirmPassword = "SecureP@ss123"
        }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private static async Task<(string AccessToken, string RefreshToken)> RegisterAndLoginAsync(HttpClient client)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        await RegisterAsync(client, email);

        var loginResponse = await client.PostAsync("/api/auth/login", CreateJsonContent(new
        {
            email,
            password = "SecureP@ss123"
        }));

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await ReadJsonAsync(loginResponse);
        return (
            json["data"]!["accessToken"]!.GetValue<string>(),
            json["data"]!["refreshToken"]!.GetValue<string>());
    }

    private static StringContent CreateJsonContent(object payload)
    {
        return new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");
    }

    private static HttpRequestMessage CreateDeleteRequest(object payload)
    {
        return new HttpRequestMessage(HttpMethod.Delete, "/api/auth/account")
        {
            Content = CreateJsonContent(payload)
        };
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonNode.Parse(content) ?? throw new InvalidOperationException("Response body was not valid JSON.");
    }
}
