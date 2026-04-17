using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProMan.Application.Common.Interfaces;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Services.ActivityLogging;

public class ActivityLogService : IActivityLogService
{
    private static readonly JsonSerializerOptions MetadataSerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IBackgroundTaskQueue _backgroundTaskQueue;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ICacheInvalidationService _cacheInvalidationService;
    private readonly ILogger<ActivityLogService> _logger;

    public ActivityLogService(
        IBackgroundTaskQueue backgroundTaskQueue,
        IServiceScopeFactory serviceScopeFactory,
        ICacheInvalidationService cacheInvalidationService,
        ILogger<ActivityLogService> logger)
    {
        _backgroundTaskQueue = backgroundTaskQueue;
        _serviceScopeFactory = serviceScopeFactory;
        _cacheInvalidationService = cacheInvalidationService;
        _logger = logger;
    }

    public async Task LogActivityAsync(
        Guid projectId,
        ActivityType type,
        string description,
        Guid performedBy,
        object? metadata = null)
    {
        try
        {
            var activityLogId = Guid.NewGuid();
            var timestamp = DateTime.UtcNow;
            var metadataJson = metadata is null
                ? null
                : JsonSerializer.Serialize(metadata, MetadataSerializerOptions);

            await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async cancellationToken =>
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                dbContext.ActivityLogs.Add(new ActivityLog
                {
                    Id = activityLogId,
                    ProjectId = projectId,
                    ActivityType = type,
                    Description = description,
                    Metadata = metadataJson,
                    PerformedBy = performedBy,
                    Timestamp = timestamp
                });

                await dbContext.SaveChangesAsync(cancellationToken);

                try
                {
                    await _cacheInvalidationService.InvalidateDashboardCacheAsync(projectId);
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(
                        exception,
                        "Failed to invalidate dashboard cache after persisting activity log for project {ProjectId}.",
                        projectId);
                }
            });

            try
            {
                await _cacheInvalidationService.InvalidateDashboardCacheAsync(projectId);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Failed to invalidate dashboard cache immediately after queueing activity log for project {ProjectId}.",
                    projectId);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to queue activity log for project {ProjectId} and activity type {ActivityType}.",
                projectId,
                type);
        }
    }
}
