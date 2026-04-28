using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Dashboard.DTOs;
using ProMan.Application.Features.Dashboard.Queries.GetDashboard;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Entities;

namespace ProMan.Application.Tests.Features.Dashboard.Handlers;

public class GetDashboardQueryHandlerTests
{
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IProjectAuthorizationService _projectAuthorizationService = Substitute.For<IProjectAuthorizationService>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();
    private readonly IDashboardService _dashboardService = Substitute.For<IDashboardService>();
    private readonly GetDashboardQueryHandler _handler;

    public GetDashboardQueryHandlerTests()
    {
        _handler = new GetDashboardQueryHandler(
            _currentUserService,
            _projectAuthorizationService,
            _cacheService,
            _dashboardService,
            Options.Create(new CacheSettings
            {
                DashboardCacheTTLSeconds = 60
            }));
    }

    [Fact]
    public async Task Handle_WhenCacheHit_ShouldReturnCachedDashboard()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var cachedDashboard = new DashboardDto
        {
            ProjectOverview = new ProjectOverviewDto
            {
                ProjectId = projectId,
                ProjectName = "Cached Project",
                Status = "Active"
            }
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new Project
            {
                Id = projectId,
                OwnerId = userId
            });
        _cacheService.GetAsync<DashboardDto>($"dashboard:{projectId}").Returns(cachedDashboard);

        var result = await _handler.Handle(new GetDashboardQuery
        {
            ProjectId = projectId
        }, CancellationToken.None);

        result.Should().BeSameAs(cachedDashboard);
        await _dashboardService.DidNotReceive().GetDashboardDataAsync(Arg.Any<Guid>());
        await _cacheService.DidNotReceive().SetAsync(
            Arg.Any<string>(),
            Arg.Any<DashboardDto>(),
            Arg.Any<TimeSpan>());
    }

    [Fact]
    public async Task Handle_WhenCacheMiss_ShouldLoadAndCacheDashboard()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var dashboard = new DashboardDto
        {
            ProjectOverview = new ProjectOverviewDto
            {
                ProjectId = projectId,
                ProjectName = "Live Project",
                Status = "Active"
            }
        };

        _currentUserService.UserId.Returns(userId);
        _projectAuthorizationService.ValidateOwnershipAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new Project
            {
                Id = projectId,
                OwnerId = userId
            });
        _cacheService.GetAsync<DashboardDto>($"dashboard:{projectId}").Returns((DashboardDto?)null);
        _dashboardService.GetDashboardDataAsync(projectId).Returns(dashboard);

        var result = await _handler.Handle(new GetDashboardQuery
        {
            ProjectId = projectId
        }, CancellationToken.None);

        result.Should().BeSameAs(dashboard);
        await _dashboardService.Received(1).GetDashboardDataAsync(projectId);
        await _cacheService.Received(1).SetAsync(
            $"dashboard:{projectId}",
            dashboard,
            Arg.Is<TimeSpan>(ttl => ttl == TimeSpan.FromSeconds(60)));
    }
}
