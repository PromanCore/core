using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProMan.Application.Common.Settings;
using ProMan.Infrastructure;
using ProMan.Infrastructure.Services.AI;

namespace ProMan.Infrastructure.Tests.Services.AI;

public class AIApiClientTests
{
    [Fact]
    public async Task SendPromptAsync_GivenOpenAiProvider_ShouldSendBearerRequestAndParseResponse()
    {
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                                        {
                                          "choices": [
                                            {
                                              "finish_reason": "stop",
                                              "message": {
                                                "content": "{\"summary\":\"ok\"}"
                                              }
                                            }
                                          ]
                                        }
                                        """)
        }));

        var client = CreateClient("OpenAI", handler);

        var result = await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        result.Provider.Should().Be("OpenAI");
        result.RawResponse.Should().Be("{\"summary\":\"ok\"}");
        handler.Requests.Should().ContainSingle();
        handler.Requests[0].AuthorizationScheme.Should().Be("Bearer");
        handler.Requests[0].RequestUri.Should().Be("https://api.openai.com/v1/chat/completions");
    }

    [Fact]
    public async Task SendPromptAsync_GivenGeminiProvider_ShouldUseApiKeyHeaderAndParseResponse()
    {
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                                        {
                                          "candidates": [
                                            {
                                              "finishReason": "STOP",
                                              "content": {
                                                "parts": [
                                                  {
                                                    "text": "{\"summary\":\"ok\"}"
                                                  }
                                                ]
                                              }
                                            }
                                          ]
                                        }
                                        """)
        }));

        var client = CreateClient("Gemini", handler);

        var result = await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        result.Provider.Should().Be("Gemini");
        result.RawResponse.Should().Be("{\"summary\":\"ok\"}");
        result.Model.Should().Be("gemini-2.5-flash");
        handler.Requests.Should().ContainSingle();
        handler.Requests[0].RequestUri.Should().Be("https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent");
        handler.Requests[0].Headers.Should().ContainKey("x-goog-api-key");
        handler.Requests[0].Headers["x-goog-api-key"].Should().ContainSingle().Which.Should().Be("test-api-key");
        handler.Requests[0].AuthorizationScheme.Should().BeNull();
    }

    [Fact]
    public async Task SendPromptAsync_GivenTransientServerFailure_ShouldRetryAndSucceed()
    {
        var handler = new StubHttpMessageHandler((_, attempt, _) =>
        {
            if (attempt == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("server error")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                                            {
                                              "choices": [
                                                {
                                                  "finish_reason": "stop",
                                                  "message": {
                                                    "content": "{\"summary\":\"ok\"}"
                                                  }
                                                }
                                              ]
                                            }
                                            """)
            });
        });

        var client = CreateClient("OpenAI", handler, maxRetries: 1);

        var result = await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        result.RawResponse.Should().Be("{\"summary\":\"ok\"}");
        handler.Requests.Should().HaveCount(2);
    }

    [Fact]
    public async Task SendPromptAsync_GivenRateLimit_ShouldRetryAndSucceed()
    {
        var handler = new StubHttpMessageHandler((_, attempt, _) =>
        {
            if (attempt == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent("rate limit")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                                            {
                                              "choices": [
                                                {
                                                  "finish_reason": "stop",
                                                  "message": {
                                                    "content": "{\"summary\":\"ok\"}"
                                                  }
                                                }
                                              ]
                                            }
                                            """)
            });
        });

        var client = CreateClient("OpenAI", handler, maxRetries: 1);

        var result = await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        result.RawResponse.Should().Be("{\"summary\":\"ok\"}");
        handler.Requests.Should().HaveCount(2);
    }

    [Fact]
    public async Task SendPromptAsync_GivenGeminiRateLimit_ShouldFailOverToNextConfiguredModel()
    {
        var handler = new StubHttpMessageHandler((request, _, _) =>
        {
            if (request.RequestUri?.ToString().Contains("gemini-3.1-flash-lite-preview", StringComparison.OrdinalIgnoreCase) == true)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent("rate limit")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                                            {
                                              "candidates": [
                                                {
                                                  "finishReason": "STOP",
                                                  "content": {
                                                    "parts": [
                                                      {
                                                        "text": "{\"summary\":\"ok\"}"
                                                      }
                                                    ]
                                                  }
                                                }
                                              ]
                                            }
                                            """)
            });
        });

        var client = CreateClient(
            "Gemini",
            handler,
            model: "gemini-3.1-flash-lite-preview",
            models: ["gemini-3.1-flash-lite-preview", "gemini-3-flash-preview", "gemini-2.5-flash-lite"]);

        var result = await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        result.Provider.Should().Be("Gemini");
        result.Model.Should().Be("gemini-3-flash-preview");
        handler.Requests.Should().HaveCount(2);
        handler.Requests[0].RequestUri.Should().Contain("gemini-3.1-flash-lite-preview");
        handler.Requests[1].RequestUri.Should().Contain("gemini-3-flash-preview");
    }

    [Fact]
    public async Task SendPromptAsync_GivenUnavailablePrimaryModel_ShouldSkipItOnSubsequentRequests()
    {
        var handler = new StubHttpMessageHandler((request, _, _) =>
        {
            if (request.RequestUri?.ToString().Contains("gemini-3.1-flash-lite-preview", StringComparison.OrdinalIgnoreCase) == true)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("""
                                                {
                                                  "error": {
                                                    "message": "Model not found"
                                                  }
                                                }
                                                """)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                                            {
                                              "candidates": [
                                                {
                                                  "finishReason": "STOP",
                                                  "content": {
                                                    "parts": [
                                                      {
                                                        "text": "{\"summary\":\"ok\"}"
                                                      }
                                                    ]
                                                  }
                                                }
                                              ]
                                            }
                                            """)
            });
        });

        var client = CreateClient(
            "Gemini",
            handler,
            model: "gemini-3.1-flash-lite-preview",
            models: ["gemini-3.1-flash-lite-preview", "gemini-3-flash-preview"]);

        await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");
        await client.SendPromptAsync("Analyze this again", "{\"summary\":\"string\"}");

        handler.Requests.Should().HaveCount(3);
        handler.Requests[0].RequestUri.Should().Contain("gemini-3.1-flash-lite-preview");
        handler.Requests[1].RequestUri.Should().Contain("gemini-3-flash-preview");
        handler.Requests[2].RequestUri.Should().Contain("gemini-3-flash-preview");
    }

    [Fact]
    public async Task SendPromptAsync_GivenRetriesFail_ShouldCountOneCircuitBreakerFailurePerPromptCall()
    {
        var handler = new StubHttpMessageHandler((_, attempt, _) =>
        {
            if (attempt <= 2)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("server error")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                                            {
                                              "choices": [
                                                {
                                                  "finish_reason": "stop",
                                                  "message": {
                                                    "content": "{\"summary\":\"ok\"}"
                                                  }
                                                }
                                              ]
                                            }
                                            """)
            });
        });

        var client = CreateClient("OpenAI", handler, maxRetries: 1, circuitBreakerThreshold: 2);

        var firstAttempt = () => client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");
        await firstAttempt.Should().ThrowAsync<ProMan.Application.Common.Exceptions.AIServiceUnavailableException>();

        var secondAttempt = await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        secondAttempt.RawResponse.Should().Be("{\"summary\":\"ok\"}");
        handler.Requests.Should().HaveCount(3);
        (await client.IsAvailableAsync()).Should().BeTrue();
    }

    [Fact]
    public async Task SendPromptAsync_GivenMalformedResponse_ShouldRetryWithJsonReminder()
    {
        var handler = new StubHttpMessageHandler((_, attempt, _) =>
        {
            if (attempt == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""
                                                {
                                                  "choices": [
                                                    {
                                                      "finish_reason": "stop",
                                                      "message": {
                                                        "content": ""
                                                      }
                                                    }
                                                  ]
                                                }
                                                """)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                                            {
                                              "choices": [
                                                {
                                                  "finish_reason": "stop",
                                                  "message": {
                                                    "content": "{\"summary\":\"ok\"}"
                                                  }
                                                }
                                              ]
                                            }
                                            """)
            });
        });

        var client = CreateClient("OpenAI", handler, maxRetries: 1);

        var result = await client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        result.RawResponse.Should().Be("{\"summary\":\"ok\"}");
        handler.Requests.Should().HaveCount(2);
        handler.Requests[1].Body.Should().Contain("Please ensure your response is valid JSON matching the specified schema");
    }

    [Fact]
    public async Task SendPromptAsync_GivenOpenCircuit_ShouldReturnServiceUnavailableWithoutCallingApi()
    {
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        var settings = Options.Create(new AISettings
        {
            Provider = "OpenAI",
            ApiKey = "test-api-key",
            Model = "gpt-4o-mini",
            CircuitBreakerThreshold = 5,
            CircuitBreakerWindowMinutes = 10,
            CircuitBreakerResetMinutes = 15
        });
        var circuitBreaker = new CircuitBreakerService(settings);
        for (var attempt = 0; attempt < 5; attempt++)
            circuitBreaker.RecordFailure("openai:gpt-4o-mini");

        var httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpClientFactory.CreateClient("AIApi").Returns(_ => new HttpClient(handler, disposeHandler: false));

        var client = new AIApiClient(
            httpClientFactory,
            circuitBreaker,
            settings,
            Substitute.For<ILogger<AIApiClient>>());

        var act = () => client.SendPromptAsync("Analyze this", "{\"summary\":\"string\"}");

        await act.Should().ThrowAsync<ProMan.Application.Common.Exceptions.AIServiceUnavailableException>()
            .WithMessage("The AI service circuit breaker is open.");
        handler.Requests.Should().BeEmpty();
        (await client.IsAvailableAsync()).Should().BeFalse();
    }

    [Fact]
    public void AddInfrastructure_ShouldConfigureNamedAiClientTimeoutFromSettings()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=(localdb)\\MSSQLLocalDB;Database=ProManTimeoutTest;Trusted_Connection=True;",
                ["AISettings:Provider"] = "Gemini",
                ["AISettings:ApiKey"] = "test-api-key",
                ["AISettings:Model"] = "gemini-2.5-flash",
                ["AISettings:TimeoutSeconds"] = "7",
                ["AISettings:RetryTimeoutSeconds"] = "11",
                ["EmailSettings:Provider"] = "Development",
                ["SecuritySettings:BcryptCostFactor"] = "4",
                ["JwtSettings:SecretKey"] = "ThisIsATestSecretKeyThatIsLongEnoughForHmacSha256!"
            })
            .Build();

        services.AddInfrastructure(configuration);
        using var serviceProvider = services.BuildServiceProvider();

        var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient("AIApi");

        client.Timeout.Should().Be(TimeSpan.FromSeconds(7));
    }

    private static AIApiClient CreateClient(
        string provider,
        StubHttpMessageHandler handler,
        int maxRetries = 0,
        int circuitBreakerThreshold = 5,
        string? model = null,
        string[]? models = null)
    {
        var httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpClientFactory.CreateClient("AIApi").Returns(_ => new HttpClient(handler, disposeHandler: false));

        var settings = Options.Create(new AISettings
        {
            Provider = provider,
            ApiKey = "test-api-key",
            Model = model ?? (provider.Equals("Gemini", StringComparison.OrdinalIgnoreCase) ? "gemini-2.5-flash" : "gpt-4o-mini"),
            Models = models ?? [],
            MaxRetries = maxRetries,
            TimeoutSeconds = 5,
            RetryTimeoutSeconds = 5,
            CircuitBreakerThreshold = circuitBreakerThreshold,
            CircuitBreakerWindowMinutes = 10,
            CircuitBreakerResetMinutes = 15
        });

        return new AIApiClient(
            httpClientFactory,
            new CircuitBreakerService(settings),
            settings,
            Substitute.For<ILogger<AIApiClient>>());
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, int, CancellationToken, Task<HttpResponseMessage>> _responseFactory;
        private int _attemptCount;

        public StubHttpMessageHandler(Func<HttpRequestMessage, int, CancellationToken, Task<HttpResponseMessage>> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        public List<CapturedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new CapturedRequest
            {
                RequestUri = request.RequestUri?.ToString(),
                AuthorizationScheme = request.Headers.Authorization?.Scheme,
                AuthorizationParameter = request.Headers.Authorization?.Parameter,
                Headers = request.Headers.ToDictionary(header => header.Key, header => header.Value.ToArray()),
                Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)
            });

            _attemptCount++;
            return await _responseFactory(request, _attemptCount, cancellationToken);
        }
    }

    private sealed class CapturedRequest
    {
        public string? RequestUri { get; init; }
        public string? AuthorizationScheme { get; init; }
        public string? AuthorizationParameter { get; init; }
        public Dictionary<string, string[]> Headers { get; init; } = [];
        public string? Body { get; init; }
    }
}
