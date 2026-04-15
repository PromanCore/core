using ProMan.Application.Features.Dashboard.DTOs;

namespace ProMan.Application.Common.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardDataAsync(Guid projectId);
}
