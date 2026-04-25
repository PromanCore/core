using FluentAssertions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Tests.Entities;

public class SuccessInputDataTests
{
    [Fact]
    public void NewSuccessInputData_ShouldHaveEmptyKPIsCollection()
    {
        var data = new SuccessInputData();

        data.ExpectedKPIs.Should().BeEmpty();
    }

    [Fact]
    public void SuccessInputData_ShouldAllowSettingAllProperties()
    {
        var data = new SuccessInputData
        {
            ProjectId = Guid.NewGuid(),
            ProjectGoalsClarity = 8,
            RequirementsStability = 7,
            StakeholderInvolvement = StakeholderInvolvement.High,
            TeamCapabilityAlignment = 9,
            ToolTechnologyReadiness = 6,
            RiskMitigationPlanning = RiskMitigationPlanning.Comprehensive,
            HistoricalPerformance = HistoricalPerformance.Excellent,
            QualityBenchmarks = 85,
            AdditionalContext = "Well-planned project"
        };

        data.ProjectGoalsClarity.Should().Be(8);
        data.RequirementsStability.Should().Be(7);
        data.StakeholderInvolvement.Should().Be(StakeholderInvolvement.High);
        data.QualityBenchmarks.Should().Be(85);
    }
}
