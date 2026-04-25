using FluentAssertions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Tests.Entities;

public class ProjectTests
{
    [Fact]
    public void NewProject_ShouldHaveActiveStatusByDefault()
    {
        var project = new Project();

        project.Status.Should().Be(ProjectStatus.Active);
    }

    [Fact]
    public void NewProject_ShouldHaveEmptyCollections()
    {
        var project = new Project();

        project.TeamMembers.Should().BeEmpty();
        project.AnalysisResults.Should().BeEmpty();
        project.Reports.Should().BeEmpty();
        project.ActivityLogs.Should().BeEmpty();
    }

    [Fact]
    public void NewProject_ShouldHaveNullOptionalProperties()
    {
        var project = new Project();

        project.Description.Should().BeNull();
        project.ProjectType.Should().BeNull();
        project.IndustryDomain.Should().BeNull();
        project.StartDate.Should().BeNull();
        project.ExpectedEndDate.Should().BeNull();
        project.ArchivedAt.Should().BeNull();
        project.RiskInputData.Should().BeNull();
        project.SuccessInputData.Should().BeNull();
    }

    [Fact]
    public void Project_ShouldAllowSettingAllProperties()
    {
        var ownerId = Guid.NewGuid();
        var startDate = new DateOnly(2026, 1, 1);
        var endDate = new DateOnly(2026, 12, 31);
        var archivedAt = DateTime.UtcNow;

        var project = new Project
        {
            OwnerId = ownerId,
            ProjectName = "Test Project",
            Description = "Test Description",
            ProjectType = ProjectType.Web,
            IndustryDomain = "Finance",
            StartDate = startDate,
            ExpectedEndDate = endDate,
            Status = ProjectStatus.Completed,
            TeamMemberCount = 5,
            ArchivedAt = archivedAt
        };

        project.OwnerId.Should().Be(ownerId);
        project.ProjectName.Should().Be("Test Project");
        project.Description.Should().Be("Test Description");
        project.ProjectType.Should().Be(ProjectType.Web);
        project.IndustryDomain.Should().Be("Finance");
        project.StartDate.Should().Be(startDate);
        project.ExpectedEndDate.Should().Be(endDate);
        project.Status.Should().Be(ProjectStatus.Completed);
        project.TeamMemberCount.Should().Be(5);
        project.ArchivedAt.Should().Be(archivedAt);
    }
}
