using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;
using ProMan.Infrastructure.Persistence.Seeders;

namespace ProMan.Infrastructure.Tests.Persistence;

public class DatabaseSeederTests
{
    [Fact]
    public async Task SeedAsync_ShouldEnsureRiskPromptTemplateExistsWithCurrentContractVariables()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var seeder = new DatabaseSeeder(context, NullLogger<DatabaseSeeder>.Instance);

        await seeder.SeedAsync();

        var riskTemplate = await context.PromptTemplates
            .SingleAsync(template => template.TemplateType == AnalysisType.Risk && template.IsActive);

        riskTemplate.TemplateName.Should().Be("Risk Assessment Analysis");
        riskTemplate.TemplateContent.Should().Contain("{{riskInputData}}");
        riskTemplate.TemplateContent.Should().Contain("{{projectContext}}");
        riskTemplate.TemplateContent.Should().Contain("{{teamContext}}");
    }

    [Fact]
    public async Task SeedAsync_ShouldEnsureSuccessPromptTemplateExistsWithCurrentContractVariables()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var seeder = new DatabaseSeeder(context, NullLogger<DatabaseSeeder>.Instance);

        await seeder.SeedAsync();

        var successTemplate = await context.PromptTemplates
            .SingleAsync(template => template.TemplateType == AnalysisType.Success && template.IsActive);

        successTemplate.TemplateName.Should().Be("Success Prediction Analysis");
        successTemplate.TemplateContent.Should().Contain("{{successInputData}}");
        successTemplate.TemplateContent.Should().Contain("{{projectContext}}");
        successTemplate.TemplateContent.Should().Contain("{{teamContext}}");
        successTemplate.TemplateContent.Should().Contain("{{riskContext}}");
    }
}
