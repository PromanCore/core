using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Settings;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Services.ActivityLogging;

public class ActivityLogRetentionService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IOptions<ActivityLogSettings> _activityLogSettings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ActivityLogRetentionService> _logger;

    public ActivityLogRetentionService(
        IServiceScopeFactory serviceScopeFactory,
        IOptions<ActivityLogSettings> activityLogSettings,
        TimeProvider timeProvider,
        ILogger<ActivityLogRetentionService> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _activityLogSettings = activityLogSettings;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = GetDelayUntilNextRun(_timeProvider.GetUtcNow(), _activityLogSettings.Value.RetentionRunTimeUtc);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                var deletedCount = await PurgeExpiredLogsAsync(stoppingToken);
                _logger.LogInformation(
                    "Purged {DeletedCount} activity logs older than {RetentionDays} days.",
                    deletedCount,
                    _activityLogSettings.Value.RetentionDays);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Failed to purge expired activity logs.");
            }
        }
    }

    internal static TimeSpan GetDelayUntilNextRun(DateTimeOffset nowUtc, TimeSpan retentionRunTimeUtc)
    {
        var nextRun = nowUtc.UtcDateTime.Date.Add(retentionRunTimeUtc);
        if (nextRun <= nowUtc.UtcDateTime)
            nextRun = nextRun.AddDays(1);

        return nextRun - nowUtc.UtcDateTime;
    }

    internal async Task<int> PurgeExpiredLogsAsync(CancellationToken cancellationToken)
    {
        var cutoff = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-_activityLogSettings.Value.RetentionDays);

        await using var scope = _serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var expiredLogs = await dbContext.ActivityLogs
            .Where(activityLog => activityLog.Timestamp < cutoff)
            .ToListAsync(cancellationToken);

        if (expiredLogs.Count == 0)
            return 0;

        dbContext.ActivityLogs.RemoveRange(expiredLogs);
        await dbContext.SaveChangesAsync(cancellationToken);

        return expiredLogs.Count;
    }
}
