using MediatR;
using ProMan.Application.Features.Dashboard.DTOs;

namespace ProMan.Application.Features.Dashboard.Queries.GetDashboard;

public class GetDashboardQuery : IRequest<DashboardDto>
{
    public Guid ProjectId { get; set; }
}
