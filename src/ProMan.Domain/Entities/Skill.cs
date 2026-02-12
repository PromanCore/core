using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class Skill : BaseEntity
{
    public Guid MemberId { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public ProficiencyLevel? ProficiencyLevel { get; set; }

    public TeamMember Member { get; set; } = null!;
}
