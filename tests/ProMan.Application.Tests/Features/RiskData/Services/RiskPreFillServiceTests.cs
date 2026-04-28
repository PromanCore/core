using FluentAssertions;
using NSubstitute;
using ProMan.Application.Features.RiskData.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.RiskData.Services;

public class RiskPreFillServiceTests
{
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly ITeamMemberRepository _teamMemberRepository = Substitute.For<ITeamMemberRepository>();
    private readonly RiskPreFillService _service;

    public RiskPreFillServiceTests()
    {
        _service = new RiskPreFillService(_projectRepository, _teamMemberRepository);
    }

    [Fact]
    public async Task GetPreFillSuggestionsAsync_GivenMixedTeam_ShouldReturnCalculatedMixedSuggestion()
    {
        var projectId = Guid.NewGuid();
        _projectRepository.GetByIdAsync(projectId, Arg.Any<CancellationToken>())
            .Returns(new Project
            {
                Id = projectId,
                ProjectName = "Risk Project",
                ProjectType = ProjectType.Web,
                IndustryDomain = "Retail"
            });
        _teamMemberRepository.GetAllByProjectAsync(projectId, Arg.Any<CancellationToken>())
            .Returns([
                CreateMember(ExperienceLevel.Junior, ProficiencyLevel.Intermediate),
                CreateMember(ExperienceLevel.Junior, ProficiencyLevel.Intermediate),
                CreateMember(ExperienceLevel.Mid, ProficiencyLevel.Advanced),
                CreateMember(ExperienceLevel.Mid, ProficiencyLevel.Advanced),
                CreateMember(ExperienceLevel.Mid, ProficiencyLevel.Advanced),
                CreateMember(ExperienceLevel.Senior, ProficiencyLevel.Expert),
                CreateMember(ExperienceLevel.Senior, ProficiencyLevel.Expert)
            ]);

        var result = await _service.GetPreFillSuggestionsAsync(projectId, CancellationToken.None);

        result.ProjectType!.SuggestedValue.Should().Be("Web");
        result.IndustryDomain!.SuggestedValue.Should().Be("Retail");
        result.TeamExperienceLevel!.SuggestedValue.Should().Be("Mixed");
        result.TeamExperienceLevel.Details.Should().Contain("2 Junior").And.Contain("3 Mid").And.Contain("2 Senior");
    }

    [Fact]
    public async Task GetPreFillSuggestionsAsync_GivenExpertTeam_ShouldReturnExpertSuggestion()
    {
        var projectId = Guid.NewGuid();
        _projectRepository.GetByIdAsync(projectId, Arg.Any<CancellationToken>())
            .Returns(new Project
            {
                Id = projectId,
                ProjectName = "Risk Project"
            });
        _teamMemberRepository.GetAllByProjectAsync(projectId, Arg.Any<CancellationToken>())
            .Returns([
                CreateMember(ExperienceLevel.Senior, ProficiencyLevel.Expert),
                CreateMember(ExperienceLevel.Lead, ProficiencyLevel.Expert)
            ]);

        var result = await _service.GetPreFillSuggestionsAsync(projectId, CancellationToken.None);

        result.TeamExperienceLevel!.SuggestedValue.Should().Be("Expert");
        result.TeamExperienceLevel.Details.Should().Contain("Expert level");
    }

    private static TeamMember CreateMember(ExperienceLevel experienceLevel, ProficiencyLevel proficiencyLevel)
    {
        return new TeamMember
        {
            Name = Guid.NewGuid().ToString("N"),
            ExperienceLevel = experienceLevel,
            Skills =
            [
                new Skill
                {
                    SkillName = "Core Skill",
                    ProficiencyLevel = proficiencyLevel
                }
            ]
        };
    }
}
