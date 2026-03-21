using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.RiskData.Commands.EnterRiskData;
using ProMan.Application.Features.RiskData.Commands.UpdateRiskData;

namespace ProMan.Application.Features.RiskData;

public static class RiskDataValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
    {
        return request switch
        {
            EnterRiskDataCommand => CreateEnterRiskDataValidationException(failures),
            UpdateRiskDataCommand => CreateUpdateRiskDataValidationException(failures),
            _ => new ValidationException(failures)
        };
    }

    private static ValidationException CreateEnterRiskDataValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (failures.Any(failure =>
                failure.PropertyName == "projectCharacteristics.projectSize"
                && failure.ErrorMessage == RiskDataContractMapper.ProjectSizeRequiredMessage))
        {
            return new ValidationException(
                RiskDataContractMapper.ProjectSizeRequiredMessage,
                failures.Select(ToDetail));
        }

        return new ValidationException(
            RiskDataContractMapper.InvalidFieldValuesMessage,
            failures.Select(ToDetail));
    }

    private static ValidationException CreateUpdateRiskDataValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (failures.Any(failure => failure.PropertyName == "updateRiskData"))
            return new ValidationException(RiskDataContractMapper.NoFieldsForUpdateMessage);

        return new ValidationException(
            RiskDataContractMapper.InvalidFieldValuesMessage,
            failures.Select(ToDetail));
    }

    private static ApiErrorDetail ToDetail(ValidationFailure failure)
    {
        return new ApiErrorDetail
        {
            Field = failure.PropertyName,
            Message = failure.ErrorMessage
        };
    }
}
