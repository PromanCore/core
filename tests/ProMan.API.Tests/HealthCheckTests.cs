using System.Net;
using FluentAssertions;

namespace ProMan.API.Tests;

public class HealthCheckTests
{
    [Fact]
    public async Task HealthCheck_ShouldReturnOk()
    {
        await using var factory = new TestApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
// Health checks
