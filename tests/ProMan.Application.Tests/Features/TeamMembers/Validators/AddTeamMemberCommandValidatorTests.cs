using FluentAssertions;
using FluentValidation.TestHelper;
using ProMan.Application.Features.TeamMembers.Commands.AddTeamMember;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Tests.Features.TeamMembers.Validators;

public class AddTeamMemberCommandValidatorTests
{
    private readonly AddTeamMemberCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Given_ValidCommand_Should_HaveNoErrors()
    {
        var command = new AddTeamMemberCommand
        {
            Name = "Alex Chen",
            Role = "Backend Developer",
            ExperienceLevel = "Senior",
            Skills =
            [
                new TeamMemberSkillInput { SkillName = "Java", ProficiencyLevel = "Expert" },
                new TeamMemberSkillInput { SkillName = "Docker", ProficiencyLevel = "Intermediate" }
            ]
        };

        var result = await _validator.TestValidateAsync(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_Given_DuplicateSkillNames_Should_HaveError()
    {
        var command = new AddTeamMemberCommand
        {
            Name = "Alex Chen",
            Skills =
            [
                new TeamMemberSkillInput { SkillName = "Java", ProficiencyLevel = "Expert" },
                new TeamMemberSkillInput { SkillName = " java ", ProficiencyLevel = "Advanced" }
            ]
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == "skills"
            && error.ErrorMessage == "Duplicate skill name: 'java'");
    }

    [Fact]
    public async Task Validate_Given_InvalidProficiencyLevel_Should_HaveError()
    {
        var command = new AddTeamMemberCommand
        {
            Name = "Alex Chen",
            Skills =
            [
                new TeamMemberSkillInput { SkillName = "Java", ProficiencyLevel = "Guru" }
            ]
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == "skills[0].proficiencyLevel"
            && error.ErrorMessage == "Invalid proficiency level. Allowed values: Beginner, Intermediate, Advanced, Expert");
    }

    [Fact]
    public async Task Validate_Given_MissingSkillName_Should_HaveError()
    {
        var command = new AddTeamMemberCommand
        {
            Name = "Alex Chen",
            Skills =
            [
                new TeamMemberSkillInput { SkillName = " " }
            ]
        };

        var result = await _validator.TestValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == "skills[0].skillName"
            && error.ErrorMessage == "Each skill must have a skill name");
    }
}
