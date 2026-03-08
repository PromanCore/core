using System.Net;
using System.Text.Json;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Domain.Exceptions;
using UnauthorizedException = ProMan.Application.Common.Exceptions.UnauthorizedException;

namespace ProMan.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, errorResponse) = exception switch
        {
            ApiException apiException => (
                (HttpStatusCode)apiException.StatusCode,
                CreateErrorResponse(apiException.Code, apiException.Message, apiException.Details)),
            AITimeoutException timeoutEx => (
                HttpStatusCode.GatewayTimeout,
                CreateErrorResponse(504, timeoutEx.Message)),
            AIRateLimitException rateLimitEx => (
                HttpStatusCode.TooManyRequests,
                CreateErrorResponse(429, rateLimitEx.Message)),
            AIAuthenticationException authenticationEx => (
                HttpStatusCode.ServiceUnavailable,
                CreateErrorResponse(503, authenticationEx.Message)),
            AIInvalidResponseException invalidResponseEx => (
                HttpStatusCode.BadGateway,
                CreateErrorResponse(502, invalidResponseEx.Message)),
            AIContentFilterException contentFilterEx => (
                HttpStatusCode.UnprocessableEntity,
                CreateErrorResponse(422, contentFilterEx.Message)),
            AIServiceUnavailableException serviceUnavailableEx => (
                HttpStatusCode.ServiceUnavailable,
                CreateErrorResponse(503, serviceUnavailableEx.Message)),
            ConfigurationException configurationEx => (
                HttpStatusCode.InternalServerError,
                CreateErrorResponse(500, configurationEx.Message)),
            UnauthorizedException unauthorizedEx => (
                HttpStatusCode.Unauthorized,
                CreateErrorResponse(401, unauthorizedEx.Message)),
            AccountLockedException lockedEx => (
                (HttpStatusCode)423,
                CreateErrorResponse(423, lockedEx.Message)),
            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                CreateErrorResponse(404, notFoundEx.Message)),
            ForbiddenException forbiddenEx => (
                HttpStatusCode.Forbidden,
                CreateErrorResponse(403, forbiddenEx.Message)),
            ConflictException conflictEx => (
                HttpStatusCode.Conflict,
                CreateErrorResponse(409, conflictEx.Message)),
            DomainException domainEx => (
                HttpStatusCode.UnprocessableEntity,
                CreateErrorResponse(422, domainEx.Message)),
            _ => (
                HttpStatusCode.InternalServerError,
                CreateErrorResponse(500, "An unexpected error occurred."))
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception occurred");
        }
        else
        {
            _logger.LogWarning(exception, "Handled exception: {ExceptionType}", exception.GetType().Name);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, options));
    }

    private static ApiErrorResponse CreateErrorResponse(
        int code,
        string message,
        IReadOnlyList<ApiErrorDetail>? details = null)
    {
        return new ApiErrorResponse
        {
            Error = new ApiError
            {
                Code = code,
                Message = message,
                Details = details ?? Array.Empty<ApiErrorDetail>()
            }
        };
    }
}
