using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Domain.Entities;
using ProMan.Infrastructure.Persistence.Context;
using Xunit.Sdk;

namespace ProMan.API.Tests;

public static class ActivityLogTestHelper
{
    public static async Task<ActivityLog> WaitForActivityLogAsync(
        WebApplicationFactory<Program> factory,
        Func<ActivityLog, bool> predicate,
        TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(3));

        while (DateTime.UtcNow < deadline)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var activityLog = (await dbContext.ActivityLogs
                    .AsNoTracking()
                    .ToListAsync())
                .FirstOrDefault(predicate);

            if (activityLog is not null)
                return activityLog;

            await Task.Delay(50);
        }

        throw new XunitException("Expected activity log was not written within the allotted time.");
    }
}
