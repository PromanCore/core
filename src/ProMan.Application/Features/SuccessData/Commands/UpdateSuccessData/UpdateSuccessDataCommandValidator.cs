using FluentValidation;
using ProMan.Application.Features.SuccessData.Commands.EnterSuccessData;

namespace ProMan.Application.Features.SuccessData.Commands.UpdateSuccessData;

public class UpdateSuccessDataCommandValidator : AbstractValidator<UpdateSuccessDataCommand>
{
    public UpdateSuccessDataCommandValidator()
    {
        RuleFor(command => command)
            .Custom((command, context) =>
            {
                if (!command.UpdateSuccessData)
                {
                    context.AddFailure("updateSuccessData", SuccessDataContractMapper.NoFieldsForUpdateMessage);
                    return;
                }

                EnterSuccessDataCommandValidator.ValidateCommand(
                    command.PlanningIndicators,
                    command.ExecutionReadiness,
                    command.PerformanceMetrics,
                    command.AdditionalContext,
                    requirePlanningIndicators: false,
                    updateMode: true,
                    context);
            });
    }
}
