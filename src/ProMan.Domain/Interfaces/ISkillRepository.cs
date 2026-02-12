using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface ISkillRepository : IRepository<Skill>
{
    Task ReplaceAllForMemberAsync(Guid memberId, IEnumerable<Skill> skills, CancellationToken cancellationToken = default);
}
