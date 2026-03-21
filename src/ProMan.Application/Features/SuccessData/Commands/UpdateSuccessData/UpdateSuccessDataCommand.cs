using System.Text.Json.Serialization;
using MediatR;
using ProMan.Application.Features.SuccessData.DTOs;

namespace ProMan.Application.Features.SuccessData.Commands.UpdateSuccessData;

public class UpdateSuccessDataCommand : IRequest<UpdateSuccessDataResultDto>
{
    private string? _additionalContext;

    [JsonIgnore]
    public Guid ProjectId { get; set; }

    [JsonIgnore]
    public bool HasAdditionalContext { get; private set; }

    [JsonIgnore]
    public bool UpdateSuccessData =>
        (PlanningIndicators?.HasAny ?? false)
        || (ExecutionReadiness?.HasAny ?? false)
        || (PerformanceMetrics?.HasAny ?? false)
        || HasAdditionalContext;

    public SuccessPlanningIndicatorsInput? PlanningIndicators { get; set; }
    public SuccessExecutionReadinessInput? ExecutionReadiness { get; set; }
    public SuccessPerformanceMetricsInput? PerformanceMetrics { get; set; }

    public string? AdditionalContext
    {
        get => _additionalContext;
        set
        {
            _additionalContext = value;
            HasAdditionalContext = true;
        }
    }
}
