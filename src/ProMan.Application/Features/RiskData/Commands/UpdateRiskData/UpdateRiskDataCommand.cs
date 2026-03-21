using System.Text.Json.Serialization;
using MediatR;
using ProMan.Application.Features.RiskData.DTOs;

namespace ProMan.Application.Features.RiskData.Commands.UpdateRiskData;

public class UpdateRiskDataCommand : IRequest<RiskInputDataDto>
{
    private string? _additionalContext;

    [JsonIgnore]
    public Guid ProjectId { get; set; }

    [JsonIgnore]
    public bool HasAdditionalContext { get; private set; }

    [JsonIgnore]
    public bool UpdateRiskData =>
        (ProjectCharacteristics?.HasAny ?? false)
        || (ProjectConstraints?.HasAny ?? false)
        || (OperationalFactors?.HasAny ?? false)
        || HasAdditionalContext;

    public RiskProjectCharacteristicsInput? ProjectCharacteristics { get; set; }
    public RiskProjectConstraintsInput? ProjectConstraints { get; set; }
    public RiskOperationalFactorsInput? OperationalFactors { get; set; }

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
