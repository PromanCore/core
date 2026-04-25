using FluentAssertions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Tests.Entities;

public class RiskInputDataTests
{
    [Fact]
    public void NewRiskInputData_ShouldHaveNullOptionalProperties()
    {
        var data = new RiskInputData();

        data.ProjectType.Should().BeNull();
        data.IndustryDomain.Should().BeNull();
        data.BudgetRange.Should().BeNull();
        data.TimelineDuration.Should().BeNull();
        data.ResourceAvailability.Should().BeNull();
        data.TeamExperienceLevel.Should().BeNull();
        data.TechnologyComplexity.Should().BeNull();
        data.ExternalDependenciesCount.Should().BeNull();
        data.ExternalDependenciesDescription.Should().BeNull();
        data.AdditionalContext.Should().BeNull();
    }

    [Fact]
    public void RiskInputData_ShouldAllowSettingAllEnumProperties()
    {
        var data = new RiskInputData
        {
            ProjectId = Guid.NewGuid(),
            ProjectSize = ProjectSize.Large,
            BudgetRange = BudgetRange.Over1M,
            TimelineDuration = TimelineDuration.Over12Months,
            ResourceAvailability = ResourceAvailability.Limited,
            TeamExperienceLevel = TeamExperienceLevel.MostlyJunior,
            TechnologyComplexity = TechnologyComplexity.High,
            ExternalDependenciesCount = 5,
            AdditionalContext = "Complex project"
        };

        data.ProjectSize.Should().Be(ProjectSize.Large);
        data.BudgetRange.Should().Be(BudgetRange.Over1M);
        data.ExternalDependenciesCount.Should().Be(5);
    }
}
