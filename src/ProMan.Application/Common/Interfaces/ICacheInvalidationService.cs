namespace ProMan.Application.Common.Interfaces;

public interface ICacheInvalidationService
{
    Task InvalidateDashboardCacheAsync(Guid projectId);
}
