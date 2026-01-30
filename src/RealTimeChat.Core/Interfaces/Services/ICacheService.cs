namespace RealTimeChat.Core.Interfaces.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    
    Task SetAsync<T>(
        string key, 
        T value, 
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default);
    
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
    
    Task<T> GetOrSetAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default);
    
    // Presence specific
    Task SetUserOnlineAsync(Guid userId, CancellationToken cancellationToken = default);
    
    Task SetUserOfflineAsync(Guid userId, CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<Guid>> GetOnlineUsersAsync(CancellationToken cancellationToken = default);
    
    Task<bool> IsUserOnlineAsync(Guid userId, CancellationToken cancellationToken = default);
    
    // Connection tracking
    Task AddConnectionAsync(
        Guid userId, 
        string connectionId,
        CancellationToken cancellationToken = default);
    
    Task RemoveConnectionAsync(
        Guid userId, 
        string connectionId,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<string>> GetUserConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    
    // Typing indicators
    Task SetTypingAsync(
        Guid userId, 
        Guid groupId,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<Guid>> GetTypingUsersAsync(
        Guid groupId,
        CancellationToken cancellationToken = default);
}
