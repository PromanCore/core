using FluentValidation;

namespace ProMan.Application.Features.Projects.Queries.GetProjects;

public class GetProjectsQueryValidator : AbstractValidator<GetProjectsQuery>
{
    public GetProjectsQueryValidator()
    {
        RuleFor(query => query.Page)
            .Must(page => IsValidPage(page))
            .WithMessage("Invalid pagination parameters");

        RuleFor(query => query.PageSize)
            .Must(pageSize => IsValidPageSize(pageSize))
            .WithMessage("Page size must be between 1 and 100");

        RuleFor(query => query.Status)
            .Must(status => status is null || ProjectContractMapper.TryParseProjectStatus(status, out _))
            .WithMessage(ProjectContractMapper.InvalidStatusFilterMessage);
    }

    private static bool IsValidPage(string? page)
    {
        return string.IsNullOrWhiteSpace(page)
               || int.TryParse(page, out var parsedPage) && parsedPage >= 1;
    }

    private static bool IsValidPageSize(string? pageSize)
    {
        return string.IsNullOrWhiteSpace(pageSize)
               || int.TryParse(pageSize, out var parsedPageSize) && parsedPageSize is >= 1 and <= 100;
    }
}
