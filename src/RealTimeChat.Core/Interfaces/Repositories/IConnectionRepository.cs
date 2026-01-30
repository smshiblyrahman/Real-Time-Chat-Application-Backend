using RealTimeChat.Core.Entities;

namespace RealTimeChat.Core.Interfaces.Repositories;

public interface IConnectionRepository : IRepository<UserConnection>
{
    Task<IReadOnlyList<UserConnection>> GetUserConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<UserConnection?> GetByConnectionIdAsync(
        string connectionId,
        CancellationToken cancellationToken = default);
    
    Task AddConnectionAsync(
        UserConnection connection,
        CancellationToken cancellationToken = default);
    
    Task RemoveConnectionAsync(
        string connectionId,
        CancellationToken cancellationToken = default);
    
    Task<bool> IsUserOnlineAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<string>> GetConnectionIdsForUsersAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default);
    
    Task<int> GetConnectionCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
