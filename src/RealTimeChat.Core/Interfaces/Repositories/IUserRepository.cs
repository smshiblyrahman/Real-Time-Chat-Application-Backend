using RealTimeChat.Core.Entities;

namespace RealTimeChat.Core.Interfaces.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    
    Task<User?> GetWithConnectionsAsync(Guid userId, CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<User>> SearchUsersAsync(
        string searchTerm, 
        int skip = 0, 
        int take = 20,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<User>> GetOnlineUsersAsync(CancellationToken cancellationToken = default);
    
    Task UpdateStatusAsync(
        Guid userId, 
        UserStatus status, 
        CancellationToken cancellationToken = default);
    
    Task UpdateLastSeenAsync(Guid userId, CancellationToken cancellationToken = default);
    
    Task<bool> IsBlockedAsync(
        Guid userId, 
        Guid targetUserId,
        CancellationToken cancellationToken = default);
}
