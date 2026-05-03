using FluentAssertions;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ProMan.API.Tests;

public class EndpointInventoryTests
{
    [Fact]
    public async Task RegisteredControllerHttpEndpoints_ShouldMatchImplementedSurface()
    {
        await using var factory = new TestApplicationFactory();

        var dataSource = factory.Services.GetServices<EndpointDataSource>();

        var endpoints = dataSource
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => new
            {
                Route = endpoint.RoutePattern.RawText,
                Methods = endpoint.Metadata
                    .OfType<HttpMethodMetadata>()
                    .SelectMany(metadata => metadata.HttpMethods)
                    .Distinct()
                    .OrderBy(method => method)
                    .ToArray()
            })
            .Where(endpoint => endpoint.Methods.Length > 0)
            .SelectMany(endpoint => endpoint.Methods.Select(method => $"{method} {endpoint.Route}"))
            .OrderBy(entry => entry)
            .ToArray();

        endpoints.Should().BeEquivalentTo(new[]
        {
            "DELETE api/auth/account",
            "GET api/auth/profile",
            "GET api/projects",
            "GET api/projects/{projectId:guid}",
            "GET api/projects/{projectId:guid}/dashboard",
            "GET api/projects/{projectId:guid}/members",
            "GET api/projects/{projectId:guid}/members/{memberId:guid}",
            "GET api/projects/{projectId:guid}/members/{memberId:guid}/analysis/analyses",
            "GET api/projects/{projectId:guid}/members/{memberId:guid}/analysis/results",
            "GET api/projects/{projectId:guid}/members/{memberId:guid}/notes",
            "GET api/projects/{projectId:guid}/reports",
            "GET api/projects/{projectId:guid}/reports/{reportId:guid}",
            "GET api/projects/{projectId:guid}/reports/{reportId:guid}/export/pdf",
            "GET api/projects/{projectId:guid}/risk/analyses",
            "GET api/projects/{projectId:guid}/risk/data",
            "GET api/projects/{projectId:guid}/risk/results",
            "GET api/projects/{projectId:guid}/success/data",
            "GET api/projects/{projectId:guid}/success/predictions",
            "GET api/projects/{projectId:guid}/success/results",
            "GET api/projects/{projectId:guid}/team/analyses",
            "GET api/projects/{projectId:guid}/team/analyses/{analysisId}",
            "GET api/projects/{projectId:guid}/team/results",
            "POST api/auth/forgot-password",
            "POST api/auth/login",
            "POST api/auth/logout",
            "POST api/auth/refresh",
            "POST api/auth/register",
            "POST api/projects",
            "POST api/projects/{projectId:guid}/archive",
            "POST api/projects/{projectId:guid}/members/{memberId:guid}/analyze",
            "POST api/projects/{projectId:guid}/restore",
            "POST api/projects/{projectId:guid}/members",
            "POST api/projects/{projectId:guid}/members/{memberId:guid}/notes",
            "POST api/projects/{projectId:guid}/reports",
            "POST api/projects/{projectId:guid}/risk/analyze",
            "POST api/projects/{projectId:guid}/risk/data",
            "POST api/projects/{projectId:guid}/success/data",
            "POST api/projects/{projectId:guid}/success/predict",
            "POST api/projects/{projectId:guid}/team/analyze",
            "POST api/auth/reset-password",
            "PUT api/auth/change-password",
            "PUT api/auth/profile",
            "PUT api/projects/{projectId:guid}",
            "PUT api/projects/{projectId:guid}/members/{memberId:guid}",
            "PUT api/projects/{projectId:guid}/risk/data",
            "PUT api/projects/{projectId:guid}/success/data",
            "DELETE api/projects/{projectId:guid}/members/{memberId:guid}",
            "DELETE api/projects/{projectId:guid}/members/{memberId:guid}/notes/{noteId:guid}",
            "DELETE api/projects/{projectId:guid}/reports/{reportId:guid}"
        });
    }
}
