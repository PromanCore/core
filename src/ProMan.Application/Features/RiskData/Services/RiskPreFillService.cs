using ProMan.Application.Features.Projects;
using ProMan.Application.Features.TeamMembers;
using ProMan.Application.Features.RiskData.DTOs;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.RiskData.Services;

public class RiskPreFillService : IRiskPreFillService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;

    public RiskPreFillService(IProjectRepository projectRepository, ITeamMemberRepository teamMemberRepository)
    {
        _projectRepository = projectRepository;
        _teamMemberRepository = teamMemberRepository;
    }

    public async Task<RiskPreFillSuggestionsDto> GetPreFillSuggestionsAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var suggestions = new RiskPreFillSuggestionsDto();
        var project = await _projectRepository.GetByIdAsync(projectId, cancellationToken);

        if (project?.ProjectType is not null)
        {
            suggestions.ProjectType = new RiskPreFillSuggestionDto
            {
                SuggestedValue = ProjectContractMapper.ToContractValue(project.ProjectType)!,
                Source = "project",
                Confidence = "exact"
            };
        }

        if (!string.IsNullOrWhiteSpace(project?.IndustryDomain))
        {
            suggestions.IndustryDomain = new RiskPreFillSuggestionDto
            {
                SuggestedValue = project.IndustryDomain!,
                Source = "project",
                Confidence = "exact"
            };
        }

        var teamMembers = await _teamMemberRepository.GetAllByProjectAsync(projectId, cancellationToken);
        if (teamMembers.Count == 0)
            return suggestions;

        var juniorCount = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Junior);
        var midCount = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Mid);
        var seniorCount = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Senior);
        var leadCount = teamMembers.Count(member => member.ExperienceLevel == ExperienceLevel.Lead);
        var unspecifiedCount = teamMembers.Count - juniorCount - midCount - seniorCount - leadCount;
        var seniorOrLeadCount = seniorCount + leadCount;

        var allSeniorOrLead = teamMembers.All(member =>
            member.ExperienceLevel is ExperienceLevel.Senior or ExperienceLevel.Lead);
        var allExpertSkills = teamMembers.All(member =>
            member.Skills.Count > 0 && member.Skills.All(skill => skill.ProficiencyLevel == ProficiencyLevel.Expert));

        TeamExperienceLevel suggestedValue;
        string details;

        if (allSeniorOrLead && allExpertSkills)
        {
            suggestedValue = TeamExperienceLevel.Expert;
            details = $"Based on {teamMembers.Count} Senior/Lead team members with all recorded skills at Expert level";
        }
        else if (seniorOrLeadCount * 2 > teamMembers.Count)
        {
            suggestedValue = TeamExperienceLevel.MostlySenior;
            details = BuildDistributionDetails(juniorCount, midCount, seniorCount, leadCount, unspecifiedCount);
        }
        else if (juniorCount * 2 > teamMembers.Count)
        {
            suggestedValue = TeamExperienceLevel.MostlyJunior;
            details = BuildDistributionDetails(juniorCount, midCount, seniorCount, leadCount, unspecifiedCount);
        }
        else
        {
            suggestedValue = TeamExperienceLevel.Mixed;
            details = BuildDistributionDetails(juniorCount, midCount, seniorCount, leadCount, unspecifiedCount);
        }

        suggestions.TeamExperienceLevel = new RiskPreFillSuggestionDto
        {
            SuggestedValue = RiskDataContractMapper.ToContractValue(suggestedValue)!,
            Source = "teamData",
            Confidence = "calculated",
            Details = details
        };

        return suggestions;
    }

    private static string BuildDistributionDetails(
        int juniorCount,
        int midCount,
        int seniorCount,
        int leadCount,
        int unspecifiedCount)
    {
        var segments = new List<string>();

        if (juniorCount > 0)
            segments.Add($"{juniorCount} Junior");

        if (midCount > 0)
            segments.Add($"{midCount} Mid");

        if (seniorCount > 0)
            segments.Add($"{seniorCount} Senior");

        if (leadCount > 0)
            segments.Add($"{leadCount} Lead");

        if (unspecifiedCount > 0)
            segments.Add($"{unspecifiedCount} Unspecified");

        return $"Based on {string.Join(", ", segments)} team members";
    }
}
