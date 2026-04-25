using FluentAssertions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Tests.Entities;

public class TeamMemberTests
{
    [Fact]
    public void NewTeamMember_ShouldHaveEmptyCollections()
    {
        var member = new TeamMember();

        member.Skills.Should().BeEmpty();
        member.FollowUpNotes.Should().BeEmpty();
        member.AnalysisResults.Should().BeEmpty();
        member.Reports.Should().BeEmpty();
    }

    [Fact]
    public void NewTeamMember_ShouldHaveNullOptionalProperties()
    {
        var member = new TeamMember();

        member.Role.Should().BeNull();
        member.ExperienceLevel.Should().BeNull();
    }

    [Fact]
    public void TeamMember_ShouldAllowSettingProperties()
    {
        var projectId = Guid.NewGuid();
        var member = new TeamMember
        {
            ProjectId = projectId,
            Name = "Jane Smith",
            Role = "Developer",
            ExperienceLevel = ExperienceLevel.Senior
        };

        member.ProjectId.Should().Be(projectId);
        member.Name.Should().Be("Jane Smith");
        member.Role.Should().Be("Developer");
        member.ExperienceLevel.Should().Be(ExperienceLevel.Senior);
    }
}
