using MediatR;
using ProMan.Application.Features.RiskData.DTOs;

namespace ProMan.Application.Features.RiskData.Commands.EnterRiskData;

public class EnterRiskDataCommand : IRequest<EnterRiskDataResultDto>
{
    public Guid ProjectId { get; set; }
    public RiskProjectCharacteristicsInput? ProjectCharacteristics { get; set; }
    public RiskProjectConstraintsInput? ProjectConstraints { get; set; }
    public RiskOperationalFactorsInput? OperationalFactors { get; set; }
    public string? AdditionalContext { get; set; }
}
