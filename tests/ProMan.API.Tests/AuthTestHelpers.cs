using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ProMan.API.Tests;

public static class AuthTestHelpers
{
    public static async Task RegisterAsync(
        HttpClient client,
        string email,
        string password = "SecureP@ss123",
        string fullName = "Sarah Johnson")
    {
        var response = await client.PostAsync("/api/auth/register", CreateJsonContent(new
        {
            fullName,
            email,
            password,
            confirmPassword = password
        }));

        if (response.StatusCode != HttpStatusCode.Created)
            throw new InvalidOperationException($"Registration failed with status {(int)response.StatusCode}.");
    }

    public static async Task<AuthSession> RegisterAndLoginAsync(
        HttpClient client,
        string? email = null,
        string password = "SecureP@ss123",
        string fullName = "Sarah Johnson")
    {
        email ??= $"user-{Guid.NewGuid():N}@example.com";
        await RegisterAsync(client, email, password, fullName);

        return await LoginAsync(client, email, password);
    }

    public static async Task<AuthSession> LoginAsync(HttpClient client, string email, string password)
    {
        var loginResponse = await client.PostAsync("/api/auth/login", CreateJsonContent(new
        {
            email,
            password
        }));

        if (loginResponse.StatusCode != HttpStatusCode.OK)
            throw new InvalidOperationException($"Login failed with status {(int)loginResponse.StatusCode}.");

        var json = await ReadJsonAsync(loginResponse);
        return new AuthSession(
            json["data"]!["accessToken"]!.GetValue<string>(),
            json["data"]!["refreshToken"]!.GetValue<string>(),
            Guid.Parse(json["data"]!["user"]!["id"]!.GetValue<string>()),
            json["data"]!["user"]!["email"]!.GetValue<string>());
    }

    public static HttpClient CreateAuthorizedClient(TestApplicationFactory factory, string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public static StringContent CreateJsonContent(object payload)
    {
        return new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");
    }

    public static HttpRequestMessage CreateDeleteRequest(string url, object payload)
    {
        return new HttpRequestMessage(HttpMethod.Delete, url)
        {
            Content = CreateJsonContent(payload)
        };
    }

    public static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonNode.Parse(content) ?? throw new InvalidOperationException("Response body was not valid JSON.");
    }
}

public record AuthSession(string AccessToken, string RefreshToken, Guid UserId, string Email);
// Shared auth helpers
