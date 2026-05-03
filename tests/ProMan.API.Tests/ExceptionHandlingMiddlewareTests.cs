using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;
using ProMan.API.Middleware;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;

namespace ProMan.API.Tests;

public class ExceptionHandlingMiddlewareTests
{
    public static IEnumerable<object[]> AiExceptionCases()
    {
        yield return [new AITimeoutException(), 504];
        yield return [new AIRateLimitException(), 429];
        yield return [new AIAuthenticationException(), 503];
        yield return [new AIInvalidResponseException(), 502];
        yield return [new AIContentFilterException(), 422];
        yield return [new AIServiceUnavailableException(), 503];
        yield return [new ConfigurationException("Missing AI template configuration."), 500];
    }

    [Theory]
    [MemberData(nameof(AiExceptionCases))]
    public async Task InvokeAsync_GivenAiException_ShouldReturnExpectedStatusCode(Exception exception, int statusCode)
    {
        var logger = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var middleware = new ExceptionHandlingMiddleware(_ => throw exception, logger);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(statusCode);

        context.Response.Body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<ApiErrorResponse>(
            context.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        response.Should().NotBeNull();
        response!.Error.Code.Should().Be(statusCode);
        response.Error.Message.Should().Be(exception.Message);
    }
}
