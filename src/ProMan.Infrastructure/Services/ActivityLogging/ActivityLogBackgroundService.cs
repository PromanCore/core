using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProMan.Application.Common.Interfaces;

namespace ProMan.Infrastructure.Services.ActivityLogging;

public class ActivityLogBackgroundService : BackgroundService
{
    private readonly IBackgroundTaskQueue _backgroundTaskQueue;
    private readonly ILogger<ActivityLogBackgroundService> _logger;

    public ActivityLogBackgroundService(
        IBackgroundTaskQueue backgroundTaskQueue,
        ILogger<ActivityLogBackgroundService> logger)
    {
        _backgroundTaskQueue = backgroundTaskQueue;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            Func<CancellationToken, ValueTask> workItem;

            try
            {
                workItem = await _backgroundTaskQueue.DequeueBackgroundWorkItemAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await workItem(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Failed to persist queued activity log.");
            }
        }
    }
}
