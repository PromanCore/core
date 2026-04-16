using ProMan.Domain.Entities;

namespace ProMan.Domain.Interfaces;

public interface IFollowUpNoteRepository : IRepository<FollowUpNote>
{
    Task<IReadOnlyList<FollowUpNote>> GetAllByMemberAsync(Guid memberId, CancellationToken cancellationToken = default);
}
