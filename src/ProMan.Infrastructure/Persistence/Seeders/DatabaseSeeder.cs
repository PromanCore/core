using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Seeders;

public class DatabaseSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(ApplicationDbContext context, ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        await SeedPromptTemplatesAsync();
        await SeedTestUserAsync();
    }

    private async Task SeedPromptTemplatesAsync()
    {
        var templates = new List<PromptTemplate>
        {
            new()
            {
                TemplateName = "Individual Member Analysis",
                TemplateType = AnalysisType.Individual,
                TemplateContent = """
                                  You are an expert HR analyst and team optimization consultant. Analyze the following team member in the context of their project and provide a comprehensive assessment.

                                  ## Project Context
                                  - Project Name: {{projectName}}
                                  - Project Type: {{projectType}}
                                  - Industry/Domain: {{industryDomain}}

                                  ## Team Member Profile
                                  - Name: {{memberName}}
                                  - Role: {{memberRole}}
                                  - Experience Level: {{memberExperienceLevel}}

                                  ## Skills
                                  {{memberSkills}}

                                  ## Follow-Up Notes / Performance Observations
                                  {{memberNotes}}

                                  Important:
                                  - All scores must be integers between 0 and 100
                                  - fitLevel must be one of: PoorFit, PartialFit, GoodFit, ExcellentFit
                                  - potentialLevel must be one of: Low, Moderate, High, Exceptional
                                  - priority must be one of: High, Medium, Low
                                  - Provide at least 1 development recommendation
                                  - Keep all text fields concise and relevant to the project context
                                  """,
                Version = 1,
                IsActive = true
            },
            new()
            {
                TemplateName = "Team Optimization Analysis",
                TemplateType = AnalysisType.Team,
                TemplateContent = """
                                  You are an expert organization design consultant specializing in software delivery teams. Analyze the following project team and provide a practical optimization assessment.

                                  ## Project Context
                                  - Project Name: {{projectName}}
                                  - Project Type: {{projectType}}
                                  - Industry/Domain: {{industryDomain}}
                                  - Description: {{projectDescription}}

                                  ## Team Size
                                  {{teamSize}}

                                  ## Team Members
                                  {{teamMembers}}

                                  Important:
                                  - All scores must be integers between 0 and 100
                                  - Highlight concrete team composition strengths and critical gaps
                                  - Prioritize recommendations by delivery impact
                                  - Focus on the current project context rather than generic advice
                                  """,
                Version = 1,
                IsActive = true
            },
            new()
            {
                TemplateName = "Risk Assessment Analysis",
                TemplateType = AnalysisType.Risk,
                TemplateContent = """
                                  You are an expert software delivery risk consultant. Analyze the following project risk inputs and produce a practical risk assessment for project leadership.

                                  ## Risk Input Data
                                  {{riskInputData}}

                                  ## Project Context
                                  {{projectContext}}

                                  ## Team Context
                                  {{teamContext}}

                                  Important:
                                  - overallRiskHealthScore must be an integer between 0 and 100
                                  - identifiedRisks must include at least 1 item
                                  - level must be one of: Low, Medium, High, Critical
                                  - likelihood and impact must be one of: Low, Medium, High
                                  - predictive warning severity must be one of: Info, Warning, Critical
                                  - actionable recommendation priority must be one of: High, Medium, Low
                                  - Keep recommendations specific to the provided project and team context
                                  """,
                Version = 1,
                IsActive = true
            },
            new()
            {
                TemplateName = "Success Prediction Analysis",
                TemplateType = AnalysisType.Success,
                TemplateContent = """
                                  You are an expert software delivery strategist. Predict the probability of project success using the provided success indicators, project context, optional team insights, and optional risk analysis findings.

                                  ## Success Input Data
                                  {{successInputData}}

                                  ## Project Context
                                  {{projectContext}}

                                  ## Team Context
                                  {{teamContext}}

                                  ## Risk Context
                                  {{riskContext}}

                                  Important:
                                  - successProbability must be an integer between 0 and 100
                                  - confidenceLevel must be one of: Low, Medium, High
                                  - keySuccessFactors must include at least 1 item
                                  - keyRiskFactors must include at least 1 item
                                  - impact must be one of: Low, Medium, High
                                  - improvement recommendation priority must be one of: High, Medium, Low
                                  - expectedDeliveryConfidence values must be one of: Low, Medium, High
                                  - Keep the summary and recommendations specific to the supplied project, team, and risk context
                                  """,
                Version = 1,
                IsActive = true
            }
        };

        foreach (var desiredTemplate in templates)
        {
            var existingTemplates = await _context.PromptTemplates
                .Where(template => template.TemplateType == desiredTemplate.TemplateType)
                .OrderByDescending(template => template.Version)
                .ToListAsync();

            var latestTemplate = existingTemplates.FirstOrDefault();
            if (latestTemplate is not null
                && latestTemplate.TemplateName == desiredTemplate.TemplateName
                && latestTemplate.TemplateContent == desiredTemplate.TemplateContent
                && latestTemplate.IsActive)
            {
                continue;
            }

            foreach (var existingTemplate in existingTemplates.Where(template => template.IsActive))
                existingTemplate.IsActive = false;

            desiredTemplate.Version = (latestTemplate?.Version ?? 0) + 1;
            await _context.PromptTemplates.AddAsync(desiredTemplate);
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Prompt templates ensured for {Count} analysis types", templates.Count);
    }

    private async Task SeedTestUserAsync()
    {
        if (await _context.Users.AnyAsync())
        {
            _logger.LogInformation("Test user already seeded, skipping");
            return;
        }

        var testUser = new User
        {
            FullName = "Test User",
            Email = "test@proman.dev",
            // BCrypt hash of "Test@12345"
            PasswordHash = "$2a$12$LJ3m4ys3Lgx/vEKTMcOLOeYFGGANtDb7NWJB5o.gHKj4xKBlYD5LO",
            FailedLoginAttempts = 0
        };

        await _context.Users.AddAsync(testUser);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Seeded test user: {Email}", testUser.Email);
    }
}
