using FluentValidation.TestHelper;
using ProMan.Application.Features.Projects.Commands.CreateProject;

namespace ProMan.Application.Tests.Features.Projects.Validators;

public class CreateProjectCommandValidatorTests
{
    private readonly CreateProjectCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Given_ValidCommand_Should_HaveNoErrors()
    {
        var command = new CreateProjectCommand
        {
            ProjectName = "E-Commerce Platform",
            Description = "Modernization project",
            ProjectType = "AI/ML",
            IndustryDomain = "Retail",
            StartDate = "2025-02-01",
            ExpectedEndDate = "2025-08-31"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_WhitespaceProjectName_Should_HaveError()
    {
        var command = new CreateProjectCommand
        {
            ProjectName = "   "
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(command => command.ProjectName)
            .WithErrorMessage("Project name is required");
    }

    [Fact]
    public async Task Validate_Given_InvalidProjectType_Should_HaveError()
    {
        var command = new CreateProjectCommand
        {
            ProjectName = "Forecasting Platform",
            ProjectType = "Game"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(command => command.ProjectType)
            .WithErrorMessage("Invalid project type. Allowed values: Web, Mobile, Desktop, API, Data, AI/ML, Embedded, Other");
    }

    [Fact]
    public async Task Validate_Given_StartDateAfterEndDate_Should_HaveError()
    {
        var command = new CreateProjectCommand
        {
            ProjectName = "Forecasting Platform",
            StartDate = "2025-09-01",
            ExpectedEndDate = "2025-08-31"
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(command => command.StartDate)
            .WithErrorMessage("Start date must be before expected end date");
    }
}
