using MediatR;
using ProMan.Application.Features.SuccessData.DTOs;

namespace ProMan.Application.Features.SuccessData.Commands.EnterSuccessData;

public class EnterSuccessDataCommand : IRequest<EnterSuccessDataResultDto>
{
    public Guid ProjectId { get; set; }
    public SuccessPlanningIndicatorsInput? PlanningIndicators { get; set; }
    public SuccessExecutionReadinessInput? ExecutionReadiness { get; set; }
    public SuccessPerformanceMetricsInput? PerformanceMetrics { get; set; }
    public string? AdditionalContext { get; set; }
}
