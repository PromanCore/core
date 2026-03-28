using System.Collections.Generic;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Common.Settings;

namespace ProMan.Infrastructure.Services.AI;

public class AIApiClient : IAIApiClient
{
    private const string ClientName = "AIApi";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CircuitBreakerService _circuitBreakerService;
    private readonly ILogger<AIApiClient> _logger;
    private readonly AISettings _settings;

    public AIApiClient(
        IHttpClientFactory httpClientFactory,
        CircuitBreakerService circuitBreakerService,
        IOptions<AISettings> settings,
        ILogger<AIApiClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _circuitBreakerService = circuitBreakerService;
        _logger = logger;
        _settings = settings.Value;
    }

    public Task<bool> IsAvailableAsync()
    {
        var models = GetConfiguredModels();
        return Task.FromResult(models.Count > 0 && models.Any(model => _circuitBreakerService.IsAvailable(GetCircuitKey(model))));
    }

    public async Task<AIApiResponse> SendPromptAsync(string prompt, string expectedResponseFormat)
    {
        EnsureConfiguration();

        var models = GetConfiguredModels();

        if (models.Count == 1)
            return await SendSingleModelPromptAsync(models[0], prompt, expectedResponseFormat);

        return await SendMultiModelPromptAsync(models, prompt, expectedResponseFormat);
    }

    private async Task<AIApiResponse> SendSingleModelPromptAsync(string model, string prompt, string expectedResponseFormat)
    {
        var retryPrompt = prompt;
        var maxAttempts = _settings.MaxRetries + 1;
        var circuitKey = GetCircuitKey(model);

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (!_circuitBreakerService.TryBeginRequest(circuitKey))
                throw new AIServiceUnavailableException("The AI service circuit breaker is open.");

            var timeout = attempt == 0
                ? TimeSpan.FromSeconds(_settings.TimeoutSeconds)
                : TimeSpan.FromSeconds(_settings.RetryTimeoutSeconds);

            try
            {
                var response = await SendProviderRequestAsync(model, retryPrompt, expectedResponseFormat, timeout);
                _circuitBreakerService.RecordSuccess(circuitKey);
                return response;
            }
            catch (Exception ex) when (ShouldRetrySingleModel(ex) && attempt < maxAttempts - 1)
            {
                _circuitBreakerService.ReleaseProbe(circuitKey);

                if (ex is AIInvalidResponseException)
                {
                    retryPrompt = AppendMalformedResponseInstruction(prompt);
                }

                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt + 1));
                _logger.LogWarning(ex, "AI request attempt {Attempt} failed. Retrying after {DelaySeconds} seconds.", attempt + 1, delay.TotalSeconds);
                await Task.Delay(delay);
            }
            catch (Exception ex) when (ShouldRetrySingleModel(ex))
            {
                _circuitBreakerService.RecordFailure(circuitKey);
                throw;
            }
        }

        throw new AIServiceUnavailableException("The AI service did not return a successful response after retries.");
    }

    private async Task<AIApiResponse> SendMultiModelPromptAsync(IReadOnlyList<string> models, string prompt, string expectedResponseFormat)
    {
        var retryPrompt = prompt;
        var maxAttempts = _settings.MaxRetries + 1;
        Exception? lastException = null;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var timeout = attempt == 0
                ? TimeSpan.FromSeconds(_settings.TimeoutSeconds)
                : TimeSpan.FromSeconds(_settings.RetryTimeoutSeconds);

            var attemptedAnyModel = false;
            var shouldRetryAfterDelay = false;

            foreach (var model in models)
            {
                var circuitKey = GetCircuitKey(model);

                if (!_circuitBreakerService.TryBeginRequest(circuitKey))
                {
                    _logger.LogInformation("Skipping AI model {Model} because its circuit breaker is open.", model);
                    continue;
                }

                attemptedAnyModel = true;

                try
                {
                    var response = await SendProviderRequestAsync(model, retryPrompt, expectedResponseFormat, timeout);
                    _circuitBreakerService.RecordSuccess(circuitKey);
                    return response;
                }
                catch (Exception ex) when (ShouldTryNextModel(ex))
                {
                    lastException = ex;

                    if (ex is AIInvalidResponseException)
                    {
                        retryPrompt = AppendMalformedResponseInstruction(prompt);
                        _circuitBreakerService.ReleaseProbe(circuitKey);
                    }
                    else if (ex is AIRateLimitException or AIModelUnavailableException)
                    {
                        _circuitBreakerService.Trip(circuitKey);
                    }
                    else
                    {
                        _circuitBreakerService.RecordFailure(circuitKey);
                    }

                    shouldRetryAfterDelay |= ShouldRetryAcrossAttempts(ex) && attempt < maxAttempts - 1;
                    _logger.LogWarning(ex, "AI model {Model} failed. Trying the next configured model.", model);
                }
            }

            if (!attemptedAnyModel)
                throw new AIServiceUnavailableException("All configured AI models are temporarily unavailable.");

            if (lastException is null)
                break;

            if (!shouldRetryAfterDelay)
                throw lastException;

            var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt + 1));
            _logger.LogWarning(lastException, "All configured AI models failed on attempt {Attempt}. Retrying after {DelaySeconds} seconds.", attempt + 1, delay.TotalSeconds);
            await Task.Delay(delay);
        }

        throw lastException ?? new AIServiceUnavailableException("The AI service did not return a successful response after retries.");
    }

    private async Task<AIApiResponse> SendProviderRequestAsync(string model, string prompt, string expectedResponseFormat, TimeSpan timeout)
    {
        var client = _httpClientFactory.CreateClient(ClientName);
        client.Timeout = timeout;

        try
        {
            return GetProviderName() switch
            {
                "gemini" => await SendGeminiRequestAsync(client, model, prompt, expectedResponseFormat, CancellationToken.None),
                "openai" => await SendOpenAiRequestAsync(client, model, prompt, expectedResponseFormat, CancellationToken.None),
                _ => throw new ConfigurationException($"Unsupported AI provider '{_settings.Provider}'.")
            };
        }
        catch (TaskCanceledException ex)
        {
            throw new AITimeoutException("The AI service timed out while processing the request.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new AIServiceUnavailableException("The AI service request failed.", ex);
        }
    }

    private async Task<AIApiResponse> SendOpenAiRequestAsync(HttpClient client, string model, string prompt, string expectedResponseFormat, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);

        var payload = new
        {
            model,
            messages = new object[]
            {
                new
                {
                    role = "system",
                    content = $"Return only valid JSON matching this response format:\n{expectedResponseFormat}"
                },
                new
                {
                    role = "user",
                    content = prompt
                }
            },
            response_format = new
            {
                type = "json_object"
            }
        };

        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        EnsureSuccessStatusCode(response.StatusCode, responseBody, model);

        using var document = JsonDocument.Parse(responseBody);
        var choice = document.RootElement.GetProperty("choices")[0];
        var finishReason = choice.GetProperty("finish_reason").GetString();

        if (string.Equals(finishReason, "content_filter", StringComparison.OrdinalIgnoreCase))
            throw new AIContentFilterException();

        var content = choice.GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content))
            throw new AIInvalidResponseException();

        return new AIApiResponse
        {
            RawResponse = content,
            Provider = "OpenAI",
            Model = model,
            FinishReason = finishReason,
            DataSourcesUsed = $"provider:openai;model:{model}"
        };
    }

    private async Task<AIApiResponse> SendGeminiRequestAsync(HttpClient client, string model, string prompt, string expectedResponseFormat, CancellationToken cancellationToken)
    {
        var requestUri = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.Add("x-goog-api-key", _settings.ApiKey);

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = $"{prompt}\n\nReturn only valid JSON matching this response format:\n{expectedResponseFormat}"
                        }
                    }
                }
            },
            generationConfig = new
            {
                responseMimeType = "application/json"
            }
        };

        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        EnsureSuccessStatusCode(response.StatusCode, responseBody, model);

        using var document = JsonDocument.Parse(responseBody);

        if (document.RootElement.TryGetProperty("promptFeedback", out var promptFeedback)
            && promptFeedback.TryGetProperty("blockReason", out var blockReason)
            && blockReason.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(blockReason.GetString()))
        {
            throw new AIContentFilterException();
        }

        var candidate = document.RootElement.GetProperty("candidates")[0];
        var finishReason = candidate.TryGetProperty("finishReason", out var finishReasonElement)
            ? finishReasonElement.GetString()
            : null;

        if (string.Equals(finishReason, "SAFETY", StringComparison.OrdinalIgnoreCase))
            throw new AIContentFilterException();

        var content = candidate.GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
        if (string.IsNullOrWhiteSpace(content))
            throw new AIInvalidResponseException();

        return new AIApiResponse
        {
            RawResponse = content,
            Provider = "Gemini",
            Model = model,
            FinishReason = finishReason,
            DataSourcesUsed = $"provider:gemini;model:{model}"
        };
    }

    private static string AppendMalformedResponseInstruction(string prompt)
    {
        return $"{prompt}\n\nPlease ensure your response is valid JSON matching the specified schema.";
    }

    private static bool ShouldTryNextModel(Exception exception)
    {
        return exception is AITimeoutException
            or AIInvalidResponseException
            or AIRateLimitException
            or AIServiceUnavailableException
            or AIModelUnavailableException;
    }

    private static bool ShouldRetrySingleModel(Exception exception)
    {
        return exception is AITimeoutException
            or AIInvalidResponseException
            or AIRateLimitException
            || exception is AIServiceUnavailableException && exception is not AIModelUnavailableException;
    }

    private static bool ShouldRetryAcrossAttempts(Exception exception)
    {
        return exception is AITimeoutException
            or AIInvalidResponseException
            or AIRateLimitException
            || exception is AIServiceUnavailableException && exception is not AIModelUnavailableException;
    }

    private static void EnsureSuccessStatusCode(HttpStatusCode statusCode, string responseBody, string model)
    {
        if ((int)statusCode is >= 200 and < 300)
            return;

        if (statusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new AIAuthenticationException();

        if (statusCode == HttpStatusCode.NotFound
            || statusCode == HttpStatusCode.BadRequest && LooksLikeMissingModel(responseBody))
        {
            throw new AIModelUnavailableException(model);
        }

        if (statusCode == HttpStatusCode.TooManyRequests)
            throw new AIRateLimitException();

        if ((int)statusCode >= 500)
            throw new AIServiceUnavailableException($"The AI service returned status code {(int)statusCode}.");

        if (responseBody.Contains("safety", StringComparison.OrdinalIgnoreCase)
            || responseBody.Contains("content filter", StringComparison.OrdinalIgnoreCase))
        {
            throw new AIContentFilterException();
        }

        throw new AIInvalidResponseException($"The AI service returned status code {(int)statusCode}.");
    }

    private static bool LooksLikeMissingModel(string responseBody)
    {
        return responseBody.Contains("model", StringComparison.OrdinalIgnoreCase)
            && (responseBody.Contains("not found", StringComparison.OrdinalIgnoreCase)
                || responseBody.Contains("not supported", StringComparison.OrdinalIgnoreCase)
                || responseBody.Contains("unknown model", StringComparison.OrdinalIgnoreCase));
    }

    private string GetProviderName()
    {
        return _settings.Provider.Trim().ToLowerInvariant();
    }

    private IReadOnlyList<string> GetConfiguredModels()
    {
        var configuredModels = _settings.Models.Length > 0
            ? _settings.Models
            : [ _settings.Model ];

        return configuredModels
            .Where(model => !string.IsNullOrWhiteSpace(model))
            .Select(model => model.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private string GetCircuitKey(string model)
    {
        return $"{GetProviderName()}:{model}";
    }

    private void EnsureConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            throw new ConfigurationException("AI API key is not configured.");

        if (GetConfiguredModels().Count == 0)
            throw new ConfigurationException("AI model is not configured.");
    }
}
