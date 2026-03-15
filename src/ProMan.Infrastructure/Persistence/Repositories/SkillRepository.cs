using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class SkillRepository : GenericRepository<Skill>, ISkillRepository
{
    public SkillRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task ReplaceAllForMemberAsync(Guid memberId, IEnumerable<Skill> skills, CancellationToken cancellationToken = default)
    {
        var existing = await DbSet.Where(s => s.MemberId == memberId).ToListAsync(cancellationToken);
        DbSet.RemoveRange(existing);
        await DbSet.AddRangeAsync(skills, cancellationToken);
    }
}
