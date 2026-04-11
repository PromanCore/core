using FluentValidation;

namespace ProMan.Application.Features.Reports.Commands.GenerateReport;

public class GenerateReportCommandValidator : AbstractValidator<GenerateReportCommand>
{
    public GenerateReportCommandValidator()
    {
        RuleFor(command => command.ReportType)
            .NotEmpty()
            .WithMessage("Report type is required");

        RuleFor(command => command)
            .Custom((command, context) =>
            {
                if (string.Equals(
                        command.ReportType?.Trim(),
                        ReportContractMapper.ToContractValue(Domain.Enums.ReportType.IndividualMember),
                        StringComparison.OrdinalIgnoreCase)
                    && !command.MemberId.HasValue)
                {
                    context.AddFailure(nameof(GenerateReportCommand.MemberId), ReportContractMapper.MemberIdRequiredMessage);
                }
            });
    }
}
