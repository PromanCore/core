using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Persistence.Repositories;
using ProMan.Infrastructure.Persistence.Seeders;
using ProMan.Infrastructure.Services;
using ProMan.Infrastructure.Services.AI;
using ProMan.Infrastructure.Services.ActivityLogging;
using ProMan.Infrastructure.Services.Auth;
using ProMan.Infrastructure.Services.Caching;
using ProMan.Infrastructure.Services.Email;
using ProMan.Infrastructure.Services.PDF;

namespace ProMan.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                    sqlOptions.CommandTimeout(30);
                }));

        // Generic repository
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Module-specific repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<IFailedLoginAttemptRepository, FailedLoginAttemptRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ITeamMemberRepository, TeamMemberRepository>();
        services.AddScoped<ISkillRepository, SkillRepository>();
        services.AddScoped<IFollowUpNoteRepository, FollowUpNoteRepository>();
        services.AddScoped<IRiskInputDataRepository, RiskInputDataRepository>();
        services.AddScoped<ISuccessInputDataRepository, SuccessInputDataRepository>();
        services.AddScoped<IExpectedKPIRepository, ExpectedKPIRepository>();
        services.AddScoped<IAnalysisResultRepository, AnalysisResultRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
        services.AddScoped<IPromptTemplateRepository, PromptTemplateRepository>();

        // Settings
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<AISettings>(configuration.GetSection(AISettings.SectionName));
        services.Configure<SecuritySettings>(configuration.GetSection(SecuritySettings.SectionName));
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.Configure<ActivityLogSettings>(configuration.GetSection(ActivityLogSettings.SectionName));
        services.Configure<CacheSettings>(configuration.GetSection(CacheSettings.SectionName));

        // Services
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
        services.AddSingleton<ICacheService, CacheService>();
        services.AddSingleton<ICacheInvalidationService, CacheInvalidationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddSingleton<IActivityLogService, ActivityLogService>();
        services.AddHostedService<ActivityLogBackgroundService>();
        services.AddHostedService<ActivityLogRetentionService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAIApiClient, AIApiClient>();
        services.AddScoped<IPromptTemplateEngine, PromptTemplateEngine>();
        services.AddSingleton<IAIResponseValidator, AIResponseValidator>();
        services.AddScoped<IAnalysisStatusService, AnalysisStatusService>();
        services.AddScoped<IReportGenerationService, Services.ReportGenerationService>();
        services.AddScoped<IPdfGenerationService, PdfGenerationService>();
        services.AddSingleton<CircuitBreakerService>();
        services.AddScoped<DatabaseSeeder>();
        services.AddSingleton<DevelopmentEmailService>();
        services.AddScoped<SmtpEmailService>();
        services.AddScoped<IEmailService>(serviceProvider =>
        {
            var emailSettings = serviceProvider.GetRequiredService<IOptions<EmailSettings>>().Value;

            if (string.Equals(emailSettings.Provider, "Development", StringComparison.OrdinalIgnoreCase))
                return serviceProvider.GetRequiredService<DevelopmentEmailService>();

            if (string.IsNullOrWhiteSpace(emailSettings.Provider)
                || string.Equals(emailSettings.Provider, "SMTP", StringComparison.OrdinalIgnoreCase))
            {
                return serviceProvider.GetRequiredService<SmtpEmailService>();
            }

            throw new InvalidOperationException(
                $"Unsupported email provider '{emailSettings.Provider}'. Supported values are SMTP and Development.");
        });

        services.AddHttpContextAccessor();
        services.AddHttpClient("AIApi", (serviceProvider, client) =>
        {
            var aiSettings = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<AISettings>>().Value;
            client.Timeout = TimeSpan.FromSeconds(aiSettings.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Add(HeaderNames.UserAgent, "ProMan-AI-Client");
        });

        var cacheProvider = configuration.GetValue<string>($"{CacheSettings.SectionName}:Provider");
        if (string.Equals(cacheProvider, "Redis", StringComparison.OrdinalIgnoreCase))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration.GetValue<string>($"{CacheSettings.SectionName}:RedisConnectionString");
            });
        }
        else
        {
            services.AddMemoryCache();
        }

        return services;
    }
}
