using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Settings;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Services.ActivityLogging;

namespace ProMan.Infrastructure.Tests.Services.ActivityLogging;

public class ActivityLogRetentionServiceTests
{
    [Fact]
    public async Task PurgeExpiredLogsAsync_Should_DeleteOnlyLogsOlderThanRetentionWindow()
    {
        var now = new DateTimeOffset(2026, 4, 23, 10, 0, 0, TimeSpan.Zero);
        var services = new ServiceCollection();
        var databaseRoot = new InMemoryDatabaseRoot();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"activity-log-retention-{Guid.NewGuid():N}", databaseRoot)
            .Options;
        services.AddScoped(_ => new ApplicationDbContext(options));

        await using var serviceProvider = services.BuildServiceProvider();
        await using (var seedScope = serviceProvider.CreateAsyncScope())
        {
            var dbContext = seedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.ActivityLogs.AddRange(
                new ActivityLog
                {
                    Id = Guid.NewGuid(),
                    ProjectId = Guid.NewGuid(),
                    ActivityType = ActivityType.ProjectCreated,
                    Description = "Old log",
                    PerformedBy = Guid.NewGuid(),
                    Timestamp = now.UtcDateTime.AddDays(-91)
                },
                new ActivityLog
                {
                    Id = Guid.NewGuid(),
                    ProjectId = Guid.NewGuid(),
                    ActivityType = ActivityType.ProjectUpdated,
                    Description = "Recent log",
                    PerformedBy = Guid.NewGuid(),
                    Timestamp = now.UtcDateTime.AddDays(-30)
                });
            await dbContext.SaveChangesAsync();
        }

        var service = new ActivityLogRetentionService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new ActivityLogSettings
            {
                RetentionDays = 90,
                RetentionRunTimeUtc = new TimeSpan(2, 0, 0)
            }),
            new StubTimeProvider(now),
            NullLogger<ActivityLogRetentionService>.Instance);

        var deletedCount = await service.PurgeExpiredLogsAsync(CancellationToken.None);

        deletedCount.Should().Be(1);

        await using var assertScope = serviceProvider.CreateAsyncScope();
        var assertContext = assertScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var remainingLogs = await assertContext.ActivityLogs.ToListAsync();
        remainingLogs.Should().ContainSingle(log => log.Description == "Recent log");
    }

    [Fact]
    public void GetDelayUntilNextRun_Should_ReturnDelayUntilNextUtcRunTime()
    {
        var now = new DateTimeOffset(2026, 4, 23, 3, 30, 0, TimeSpan.Zero);

        var delay = ActivityLogRetentionService.GetDelayUntilNextRun(now, new TimeSpan(2, 0, 0));

        delay.Should().Be(TimeSpan.FromHours(22.5));
    }

    private sealed class StubTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public StubTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _utcNow;
        }
    }
}
