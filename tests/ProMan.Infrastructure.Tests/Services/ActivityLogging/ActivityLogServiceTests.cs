using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ProMan.Application.Common.Interfaces;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Services.ActivityLogging;

namespace ProMan.Infrastructure.Tests.Services.ActivityLogging;

public class ActivityLogServiceTests
{
    [Fact]
    public async Task LogActivityAsync_Should_QueueAndPersistActivityLog()
    {
        var queue = new BackgroundTaskQueue();
        var services = new ServiceCollection();
        var databaseRoot = new InMemoryDatabaseRoot();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"activity-log-service-{Guid.NewGuid():N}", databaseRoot)
            .Options;
        services.AddScoped(_ => new ApplicationDbContext(options));

        await using var serviceProvider = services.BuildServiceProvider();
        var cacheInvalidationService = Substitute.For<ICacheInvalidationService>();
        var service = new ActivityLogService(
            queue,
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            cacheInvalidationService,
            NullLogger<ActivityLogService>.Instance);

        var projectId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await service.LogActivityAsync(
            projectId,
            ActivityType.ProjectCreated,
            "Project created.",
            userId,
            new
            {
                projectName = "Atlas",
                version = 3
            });

        await cacheInvalidationService.Received(1).InvalidateDashboardCacheAsync(projectId);

        var workItem = await queue.DequeueBackgroundWorkItemAsync(CancellationToken.None);
        await workItem(CancellationToken.None);

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var activityLog = await dbContext.ActivityLogs.SingleAsync();

        activityLog.ProjectId.Should().Be(projectId);
        activityLog.ActivityType.Should().Be(ActivityType.ProjectCreated);
        activityLog.Description.Should().Be("Project created.");
        activityLog.PerformedBy.Should().Be(userId);
        activityLog.Metadata.Should().Contain("\"projectName\":\"Atlas\"");
        activityLog.Metadata.Should().Contain("\"version\":3");
        await cacheInvalidationService.Received(2).InvalidateDashboardCacheAsync(projectId);
    }

    [Fact]
    public async Task LogActivityAsync_WhenMetadataSerializationFails_Should_NotThrowOrQueueWorkItem()
    {
        var queue = Substitute.For<IBackgroundTaskQueue>();
        var serviceScopeFactory = Substitute.For<IServiceScopeFactory>();
        var cacheInvalidationService = Substitute.For<ICacheInvalidationService>();
        var service = new ActivityLogService(
            queue,
            serviceScopeFactory,
            cacheInvalidationService,
            NullLogger<ActivityLogService>.Instance);

        var metadata = new RecursiveMetadata();
        metadata.Self = metadata;

        var act = () => service.LogActivityAsync(
            Guid.NewGuid(),
            ActivityType.ProjectCreated,
            "Project created.",
            Guid.NewGuid(),
            metadata);

        await act.Should().NotThrowAsync();
        await queue.DidNotReceive().QueueBackgroundWorkItemAsync(Arg.Any<Func<CancellationToken, ValueTask>>());
        await cacheInvalidationService.DidNotReceive().InvalidateDashboardCacheAsync(Arg.Any<Guid>());
    }

    private sealed class RecursiveMetadata
    {
        public RecursiveMetadata? Self { get; set; }
    }
}
