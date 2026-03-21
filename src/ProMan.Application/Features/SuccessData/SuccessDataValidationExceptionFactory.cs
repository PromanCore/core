using FluentValidation.Results;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.SuccessData.Commands.EnterSuccessData;
using ProMan.Application.Features.SuccessData.Commands.UpdateSuccessData;

namespace ProMan.Application.Features.SuccessData;

public static class SuccessDataValidationExceptionFactory
{
    public static ValidationException Create<TRequest>(TRequest request, IReadOnlyList<ValidationFailure> failures)
    {
        return request switch
        {
            EnterSuccessDataCommand => CreateEnterSuccessDataValidationException(failures),
            UpdateSuccessDataCommand => CreateUpdateSuccessDataValidationException(failures),
            _ => new ValidationException(failures)
        };
    }

    private static ValidationException CreateEnterSuccessDataValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (failures.Any(failure =>
                (failure.PropertyName == "planningIndicators.projectGoalsClarity"
                 && failure.ErrorMessage == SuccessDataContractMapper.ProjectGoalsClarityRequiredMessage)
                || (failure.PropertyName == "planningIndicators.requirementsStability"
                    && failure.ErrorMessage == SuccessDataContractMapper.RequirementsStabilityRequiredMessage)))
        {
            return new ValidationException(
                SuccessDataContractMapper.RequiredPlanningIndicatorsMessage,
                failures.Select(ToDetail));
        }

        if (failures.Any(failure =>
                failure.PropertyName == "performanceMetrics.expectedKPIs"
                && failure.ErrorMessage == SuccessDataContractMapper.MaxKpisMessage))
        {
            return new ValidationException(
                SuccessDataContractMapper.MaxKpisMessage,
                failures.Select(ToDetail));
        }

        if (failures.Any(failure => failure.ErrorMessage == SuccessDataContractMapper.KpiNameRequiredMessage))
        {
            return new ValidationException(
                SuccessDataContractMapper.KpiNameRequiredMessage,
                failures.Select(ToDetail));
        }

        return new ValidationException(
            SuccessDataContractMapper.InvalidFieldValuesMessage,
            failures.Select(ToDetail));
    }

    private static ValidationException CreateUpdateSuccessDataValidationException(IReadOnlyList<ValidationFailure> failures)
    {
        if (failures.Any(failure => failure.PropertyName == "updateSuccessData"))
            return new ValidationException(SuccessDataContractMapper.NoFieldsForUpdateMessage);

        if (failures.Any(failure =>
                failure.PropertyName == "performanceMetrics.expectedKPIs"
                && failure.ErrorMessage == SuccessDataContractMapper.MaxKpisMessage))
        {
            return new ValidationException(
                SuccessDataContractMapper.MaxKpisMessage,
                failures.Select(ToDetail));
        }

        if (failures.Any(failure => failure.ErrorMessage == SuccessDataContractMapper.KpiNameRequiredMessage))
        {
            return new ValidationException(
                SuccessDataContractMapper.KpiNameRequiredMessage,
                failures.Select(ToDetail));
        }

        return new ValidationException(
            SuccessDataContractMapper.InvalidFieldValuesMessage,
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
