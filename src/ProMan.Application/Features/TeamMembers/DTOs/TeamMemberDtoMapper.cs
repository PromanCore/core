using ProMan.Domain.Entities;

namespace ProMan.Application.Features.TeamMembers.DTOs;

internal static class TeamMemberDtoMapper
{
    public static TeamMemberDto ToDto(this TeamMember member, IEnumerable<Skill>? skills = null)
    {
        return new TeamMemberDto
        {
            Id = member.Id,
            Name = member.Name,
            Role = member.Role,
            ExperienceLevel = TeamMembersContractMapper.ToContractValue(member.ExperienceLevel),
            Skills = MapSkills(skills ?? member.Skills),
            CreatedAt = member.CreatedAt,
            UpdatedAt = member.UpdatedAt
        };
    }

    public static TeamMemberDetailsDto ToDetailsDto(
        this TeamMember member,
        IEnumerable<FollowUpNote>? followUpNotes = null,
        AnalysisResult? latestAnalysis = null)
    {
        return new TeamMemberDetailsDto
        {
            Id = member.Id,
            Name = member.Name,
            Role = member.Role,
            ExperienceLevel = TeamMembersContractMapper.ToContractValue(member.ExperienceLevel),
            Skills = MapSkills(member.Skills),
            FollowUpNotes = (followUpNotes ?? member.FollowUpNotes)
                .OrderByDescending(note => note.CreatedAt)
                .Select(note => new TeamMemberFollowUpNoteDto
                {
                    Id = note.Id,
                    Title = note.Title,
                    Content = note.Content,
                    CreatedAt = note.CreatedAt
                })
                .ToArray(),
            LatestAnalysis = latestAnalysis is null
                ? null
                : new TeamMemberLatestAnalysisDto
                {
                    AnalysisId = latestAnalysis.Id,
                    Timestamp = latestAnalysis.UpdatedAt,
                    Version = latestAnalysis.Version
                },
            CreatedAt = member.CreatedAt,
            UpdatedAt = member.UpdatedAt
        };
    }

    private static IReadOnlyList<TeamMemberSkillDto> MapSkills(IEnumerable<Skill> skills)
    {
        return skills
            .Select(skill => new TeamMemberSkillDto
            {
                SkillName = skill.SkillName,
                ProficiencyLevel = TeamMembersContractMapper.ToContractValue(skill.ProficiencyLevel)
            })
            .ToArray();
    }
}
