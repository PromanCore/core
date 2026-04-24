using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.API.Tests;

public class TestApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName;
    private readonly IReadOnlyDictionary<string, string?> _configurationOverrides;
    private readonly string _environmentName;
    private readonly bool _useInMemoryDatabase;

    public TestApplicationFactory(
        string? databaseName = null,
        IReadOnlyDictionary<string, string?>? configurationOverrides = null,
        string environmentName = "Testing",
        bool useInMemoryDatabase = true)
    {
        _databaseName = databaseName ?? $"proman-tests-{Guid.NewGuid():N}";
        _configurationOverrides = configurationOverrides ?? new Dictionary<string, string?>();
        _environmentName = environmentName;
        _useInMemoryDatabase = useInMemoryDatabase;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environmentName);
        builder.ConfigureAppConfiguration((_, config) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"] = "ThisIsATestSecretKeyThatIsLongEnoughForHmacSha256!",
                ["JwtSettings:Issuer"] = "ProMan",
                ["JwtSettings:Audience"] = "ProManClient",
                ["JwtSettings:AccessTokenExpirationMinutes"] = "30",
                ["JwtSettings:RefreshTokenExpirationDays"] = "7",
                ["AISettings:Provider"] = "OpenAI",
                ["AISettings:ApiKey"] = "test-api-key",
                ["AISettings:Model"] = "gpt-4o-mini",
                ["AISettings:MaxRetries"] = "2",
                ["AISettings:TimeoutSeconds"] = "5",
                ["AISettings:RetryTimeoutSeconds"] = "5",
                ["AISettings:CircuitBreakerThreshold"] = "5",
                ["AISettings:CircuitBreakerWindowMinutes"] = "10",
                ["AISettings:CircuitBreakerResetMinutes"] = "15",
                ["SecuritySettings:BcryptCostFactor"] = "4",
                ["SecuritySettings:MaxFailedLoginAttempts"] = "5",
                ["SecuritySettings:LockoutDurationMinutes"] = "15",
                ["SecuritySettings:PasswordResetTokenExpirationMinutes"] = "15",
                ["SecuritySettings:PasswordResetRateLimitSeconds"] = "120",
                ["ActivityLogSettings:RetentionDays"] = "36500",
                ["ActivityLogSettings:RetentionRunTimeUtc"] = "23:59:59",
                ["EmailSettings:Provider"] = "Development",
                ["EmailSettings:FromAddress"] = "noreply@proman.test",
                ["EmailSettings:FromName"] = "ProMan Test",
                ["EmailSettings:PasswordResetBaseUrl"] = "http://localhost:5173/reset-password"
            };

            foreach (var (key, value) in _configurationOverrides)
                settings[key] = value;

            config.AddInMemoryCollection(settings);
        });
        builder.ConfigureServices(services =>
        {
            if (!_useInMemoryDatabase)
                return;

            var descriptorsToRemove = services
                .Where(descriptor => descriptor.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)
                                     || descriptor.ServiceType == typeof(ApplicationDbContext))
                .ToList();

            foreach (var descriptor in descriptorsToRemove)
                services.Remove(descriptor);

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}
// Testing constants
