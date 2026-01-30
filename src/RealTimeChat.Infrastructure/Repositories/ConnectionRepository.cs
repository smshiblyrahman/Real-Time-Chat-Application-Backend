using Microsoft.EntityFrameworkCore;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces.Repositories;
using RealTimeChat.Infrastructure.Data;

namespace RealTimeChat.Infrastructure.Repositories;

public class ConnectionRepository : Repository<UserConnection>, IConnectionRepository
{
    public ConnectionRepository(ChatDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<UserConnection>> GetUserConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(c => c.UserId == userId && c.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserConnection?> GetByConnectionIdAsync(
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.ConnectionId == connectionId, cancellationToken);
    }

    public async Task AddConnectionAsync(
        UserConnection connection,
        CancellationToken cancellationToken = default)
    {
        await _dbSet.AddAsync(connection, cancellationToken);
    }

    public async Task RemoveConnectionAsync(
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        await _dbSet
            .Where(c => c.ConnectionId == connectionId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.IsActive, false)
                .SetProperty(c => c.DisconnectedAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async Task<bool> IsUserOnlineAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AnyAsync(c => c.UserId == userId && c.IsActive, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetConnectionIdsForUsersAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(c => userIds.Contains(c.UserId) && c.IsActive)
            .Select(c => c.ConnectionId)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetConnectionCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .CountAsync(c => c.UserId == userId && c.IsActive, cancellationToken);
    }
}
