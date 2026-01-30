using Microsoft.EntityFrameworkCore;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces.Repositories;
using RealTimeChat.Infrastructure.Data;

namespace RealTimeChat.Infrastructure.Repositories;

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(ChatDbContext context) : base(context)
    {
    }

    public async Task<User?> GetByUsernameAsync(
        string username, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower(), 
                cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(
        string email, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower(), 
                cancellationToken);
    }

    public async Task<User?> GetWithConnectionsAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(u => u.Connections.Where(c => c.IsActive))
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> SearchUsersAsync(
        string searchTerm,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        var normalizedSearch = searchTerm.ToLower();
        
        return await _dbSet
            .Where(u => u.Username.ToLower().Contains(normalizedSearch) ||
                       (u.DisplayName != null && u.DisplayName.ToLower().Contains(normalizedSearch)))
            .OrderBy(u => u.Username)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetOnlineUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(u => u.Status == UserStatus.Online || u.Status == UserStatus.Away)
            .OrderBy(u => u.Username)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateStatusAsync(
        Guid userId,
        UserStatus status,
        CancellationToken cancellationToken = default)
    {
        await _dbSet
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.Status, status)
                .SetProperty(u => u.UpdatedAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async Task UpdateLastSeenAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        await _dbSet
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.LastSeenAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async Task<bool> IsBlockedAsync(
        Guid userId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        return await _context.UserBlocks
            .AnyAsync(ub => 
                (ub.BlockerId == userId && ub.BlockedUserId == targetUserId) ||
                (ub.BlockerId == targetUserId && ub.BlockedUserId == userId),
                cancellationToken);
    }
}
