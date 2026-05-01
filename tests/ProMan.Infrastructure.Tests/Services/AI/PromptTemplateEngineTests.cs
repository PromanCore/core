using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Services.AI;

namespace ProMan.Infrastructure.Tests.Services.AI;

public class PromptTemplateEngineTests
{
    private readonly IPromptTemplateRepository _promptTemplateRepository = Substitute.For<IPromptTemplateRepository>();
    private readonly PromptTemplateEngine _engine;

    public PromptTemplateEngineTests()
    {
        _engine = new PromptTemplateEngine(_promptTemplateRepository);
    }

    [Fact]
    public async Task BuildPromptAsync_GivenActiveTemplate_ShouldInjectVariablesAndAppendSchema()
    {
        _promptTemplateRepository.GetActiveByTypeAsync(AnalysisType.Individual, Arg.Any<CancellationToken>())
            .Returns(new PromptTemplate
            {
                TemplateType = AnalysisType.Individual,
                TemplateContent = "Analyze {{memberName}} with skills {{memberSkills}}"
            });

        var prompt = await _engine.BuildPromptAsync(AnalysisType.Individual, new Dictionary<string, object>
        {
            ["memberName"] = "Amina Hassan",
            ["memberSkills"] = new[] { "C#", "Leadership" }
        });

        prompt.Should().Contain("Amina Hassan");
        prompt.Should().Contain("Leadership");
        prompt.Should().Contain("Context variables:");
        prompt.Should().Contain("\"summary\"");
    }

    [Fact]
    public async Task BuildPromptAsync_GivenLegacySeededPlaceholder_ShouldPopulateAggregateAlias()
    {
        _promptTemplateRepository.GetActiveByTypeAsync(AnalysisType.Individual, Arg.Any<CancellationToken>())
            .Returns(new PromptTemplate
            {
                TemplateType = AnalysisType.Individual,
                TemplateContent = "Analyze {{MemberData}}"
            });

        var prompt = await _engine.BuildPromptAsync(AnalysisType.Individual, new Dictionary<string, object>
        {
            ["memberName"] = "Amina Hassan",
            ["memberRole"] = "Backend Engineer"
        });

        prompt.Should().Contain("Amina Hassan");
        prompt.Should().Contain("Backend Engineer");
        prompt.Should().NotContain("{{MemberData}}");
    }

    [Fact]
    public async Task BuildPromptAsync_GivenMissingTemplate_ShouldThrowConfigurationException()
    {
        var act = () => _engine.BuildPromptAsync(AnalysisType.Team, new Dictionary<string, object>());

        await act.Should().ThrowAsync<ConfigurationException>()
            .WithMessage("No active prompt template found*");
    }
}
