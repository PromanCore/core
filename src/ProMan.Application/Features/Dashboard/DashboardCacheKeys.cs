namespace ProMan.Application.Features.Dashboard;

public static class DashboardCacheKeys
{
    public static string GetProjectDashboardKey(Guid projectId) => $"dashboard:{projectId}";
}
