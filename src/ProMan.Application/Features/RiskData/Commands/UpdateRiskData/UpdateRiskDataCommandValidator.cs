using FluentValidation;
using ProMan.Application.Features.RiskData.Commands.EnterRiskData;

namespace ProMan.Application.Features.RiskData.Commands.UpdateRiskData;

public class UpdateRiskDataCommandValidator : AbstractValidator<UpdateRiskDataCommand>
{
    public UpdateRiskDataCommandValidator()
    {
        RuleFor(command => command)
            .Custom((command, context) =>
            {
                if (!command.UpdateRiskData)
                {
                    context.AddFailure("updateRiskData", RiskDataContractMapper.NoFieldsForUpdateMessage);
                    return;
                }

                EnterRiskDataCommandValidator.ValidateCommand(
                    command.ProjectCharacteristics,
                    command.ProjectConstraints,
                    command.OperationalFactors,
                    command.AdditionalContext,
                    requireProjectSize: false,
                    updateMode: true,
                    context);
            });
    }
}
