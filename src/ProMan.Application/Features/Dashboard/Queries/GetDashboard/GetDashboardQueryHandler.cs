using MediatR;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Dashboard.DTOs;
using ProMan.Application.Features.Projects.Services;

namespace ProMan.Application.Features.Dashboard.Queries.GetDashboard;

public class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProjectAuthorizationService _projectAuthorizationService;
    private readonly ICacheService _cacheService;
    private readonly IDashboardService _dashboardService;
    private readonly CacheSettings _cacheSettings;

    public GetDashboardQueryHandler(
        ICurrentUserService currentUserService,
        IProjectAuthorizationService projectAuthorizationService,
        ICacheService cacheService,
        IDashboardService dashboardService,
        IOptions<CacheSettings> cacheSettings)
    {
        _currentUserService = currentUserService;
        _projectAuthorizationService = projectAuthorizationService;
        _cacheService = cacheService;
        _dashboardService = dashboardService;
        _cacheSettings = cacheSettings.Value;
    }

    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User is not authenticated.");

        await _projectAuthorizationService.ValidateOwnershipAsync(request.ProjectId, userId, cancellationToken);

        var cacheKey = DashboardCacheKeys.GetProjectDashboardKey(request.ProjectId);
        var cachedDashboard = await _cacheService.GetAsync<DashboardDto>(cacheKey);
        if (cachedDashboard is not null)
            return cachedDashboard;

        var dashboard = await _dashboardService.GetDashboardDataAsync(request.ProjectId);
        var ttl = TimeSpan.FromSeconds(Math.Max(1, _cacheSettings.DashboardCacheTTLSeconds));

        await _cacheService.SetAsync(cacheKey, dashboard, ttl);

        return dashboard;
    }
}
