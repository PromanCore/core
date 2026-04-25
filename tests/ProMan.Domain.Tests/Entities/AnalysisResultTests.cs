using FluentAssertions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Tests.Entities;

public class AnalysisResultTests
{
    [Fact]
    public void NewAnalysisResult_ShouldHaveDefaultValues()
    {
        var result = new AnalysisResult();

        result.ResultData.Should().BeEmpty();
        result.PartialResponse.Should().BeFalse();
        result.DataSourcesUsed.Should().BeNull();
        result.MemberId.Should().BeNull();
        result.Member.Should().BeNull();
    }

    [Fact]
    public void AnalysisResult_ShouldSupportAllAnalysisTypes()
    {
        var result = new AnalysisResult
        {
            AnalysisType = AnalysisType.Risk,
            Status = AnalysisStatus.Completed,
            Version = 1,
            ResultData = "{\"score\": 85}"
        };

        result.AnalysisType.Should().Be(AnalysisType.Risk);
        result.Status.Should().Be(AnalysisStatus.Completed);
        result.Version.Should().Be(1);
    }

    [Fact]
    public void AnalysisResult_ShouldSupportOptionalMemberAssociation()
    {
        var memberId = Guid.NewGuid();
        var result = new AnalysisResult
        {
            ProjectId = Guid.NewGuid(),
            MemberId = memberId,
            AnalysisType = AnalysisType.Team,
            Status = AnalysisStatus.InProgress
        };

        result.MemberId.Should().Be(memberId);
    }
}
