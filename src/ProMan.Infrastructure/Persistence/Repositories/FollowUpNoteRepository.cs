using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class FollowUpNoteRepository : GenericRepository<FollowUpNote>, IFollowUpNoteRepository
{
    public FollowUpNoteRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<FollowUpNote>> GetAllByMemberAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(fn => fn.MemberId == memberId)
            .OrderByDescending(fn => fn.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
