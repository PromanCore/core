using ProMan.Application.Common.Interfaces;
using ProMan.Application.Features.Dashboard;

namespace ProMan.Infrastructure.Services.Caching;

public class CacheInvalidationService : ICacheInvalidationService
{
    private readonly ICacheService _cacheService;

    public CacheInvalidationService(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }

    public Task InvalidateDashboardCacheAsync(Guid projectId)
    {
        return _cacheService.RemoveAsync(DashboardCacheKeys.GetProjectDashboardKey(projectId));
    }
}
