using System.Text.Json.Serialization;
using MediatR;
using ProMan.Application.Features.TeamMembers.DTOs;

namespace ProMan.Application.Features.TeamMembers.Commands.UpdateTeamMember;

public class UpdateTeamMemberCommand : IRequest<TeamMemberDto>
{
    private string? _name;
    private string? _role;
    private string? _experienceLevel;
    private List<TeamMemberSkillInput>? _skills;

    [JsonIgnore]
    public Guid ProjectId { get; set; }

    [JsonIgnore]
    public Guid MemberId { get; set; }

    [JsonIgnore]
    public bool UpdateMember => HasName || HasRole || HasExperienceLevel || HasSkills;

    [JsonIgnore]
    public bool HasName { get; private set; }

    [JsonIgnore]
    public bool HasRole { get; private set; }

    [JsonIgnore]
    public bool HasExperienceLevel { get; private set; }

    [JsonIgnore]
    public bool HasSkills { get; private set; }

    public string? Name
    {
        get => _name;
        set
        {
            _name = value;
            HasName = true;
        }
    }

    public string? Role
    {
        get => _role;
        set
        {
            _role = value;
            HasRole = true;
        }
    }

    public string? ExperienceLevel
    {
        get => _experienceLevel;
        set
        {
            _experienceLevel = value;
            HasExperienceLevel = true;
        }
    }

    public List<TeamMemberSkillInput>? Skills
    {
        get => _skills;
        set
        {
            _skills = value;
            HasSkills = true;
        }
    }
}
