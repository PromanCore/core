using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Dashboard.DTOs;
using ProMan.Infrastructure.Services.Caching;

namespace ProMan.Infrastructure.Tests.Services.Caching;

public class CacheServiceTests
{
    [Fact]
    public async Task MemoryCacheProvider_ShouldRoundTripAndRemoveValues()
    {
        var services = new ServiceCollection();
        services.AddMemoryCache();
        services.AddOptions();
        services.Configure<CacheSettings>(options =>
        {
            options.Provider = "InMemory";
        });
        services.AddSingleton<ICacheService, CacheService>();

        await using var serviceProvider = services.BuildServiceProvider();
        var cacheService = serviceProvider.GetRequiredService<ICacheService>();
        const string cacheKey = "dashboard:test";
        var dashboard = new DashboardDto
        {
            ProjectOverview = new ProjectOverviewDto
            {
                ProjectId = Guid.NewGuid(),
                ProjectName = "Atlas",
                Status = "Active"
            }
        };

        await cacheService.SetAsync(cacheKey, dashboard, TimeSpan.FromMinutes(1));

        var cachedValue = await cacheService.GetAsync<DashboardDto>(cacheKey);

        cachedValue.Should().NotBeNull();
        cachedValue!.ProjectOverview.ProjectName.Should().Be("Atlas");

        await cacheService.RemoveAsync(cacheKey);

        (await cacheService.GetAsync<DashboardDto>(cacheKey)).Should().BeNull();
    }
}
