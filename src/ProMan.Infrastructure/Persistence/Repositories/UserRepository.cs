using Microsoft.EntityFrameworkCore;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Persistence.Repositories;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(u => u.Email == email.ToLower(), cancellationToken);
    }

    public async Task<bool> ExistsWithEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await DbSet.AnyAsync(u => u.Email == email.ToLower(), cancellationToken);
    }

    public async Task<bool> ExistsWithEmailExcludingUserAsync(string email, Guid excludedUserId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet.AnyAsync(
            user => user.Email == email.ToLower() && user.Id != excludedUserId,
            cancellationToken);
    }
}
