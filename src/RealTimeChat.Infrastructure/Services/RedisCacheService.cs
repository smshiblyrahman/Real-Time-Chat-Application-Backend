using System.Text.Json;
using RealTimeChat.Core.Interfaces.Services;
using StackExchange.Redis;

namespace RealTimeChat.Infrastructure.Services;

public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;
    private readonly JsonSerializerOptions _jsonOptions;

    private const string OnlineUsersKey = "presence:online";
    private const string UserConnectionsKeyPrefix = "connections:user:";
    private const string TypingKeyPrefix = "typing:group:";

    public RedisCacheService(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _database = redis.GetDatabase();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var value = await _database.StringGetAsync(key);
        if (value.IsNullOrEmpty)
            return default;

        return JsonSerializer.Deserialize<T>(value!, _jsonOptions);
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var serialized = JsonSerializer.Serialize(value, _jsonOptions);
        await _database.StringSetAsync(key, serialized, expiration);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        await _database.KeyDeleteAsync(key);
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _database.KeyExistsAsync(key);
    }

    public async Task<T> GetOrSetAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await GetAsync<T>(key, cancellationToken);
        if (existing != null)
            return existing;

        var value = await factory();
        await SetAsync(key, value, expiration, cancellationToken);
        return value;
    }

    // Presence tracking
    public async Task SetUserOnlineAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _database.SetAddAsync(OnlineUsersKey, userId.ToString());
        await _database.StringSetAsync(
            $"presence:user:{userId}",
            DateTime.UtcNow.ToString("O"),
            TimeSpan.FromMinutes(5));
    }

    public async Task SetUserOfflineAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _database.SetRemoveAsync(OnlineUsersKey, userId.ToString());
        await _database.KeyDeleteAsync($"presence:user:{userId}");
    }

    public async Task<IReadOnlyList<Guid>> GetOnlineUsersAsync(CancellationToken cancellationToken = default)
    {
        var members = await _database.SetMembersAsync(OnlineUsersKey);
        return members
            .Select(m => Guid.Parse(m.ToString()))
            .ToList();
    }

    public async Task<bool> IsUserOnlineAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _database.SetContainsAsync(OnlineUsersKey, userId.ToString());
    }

    // Connection tracking
    public async Task AddConnectionAsync(
        Guid userId,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        var key = $"{UserConnectionsKeyPrefix}{userId}";
        await _database.SetAddAsync(key, connectionId);
        await _database.KeyExpireAsync(key, TimeSpan.FromDays(1));
    }

    public async Task RemoveConnectionAsync(
        Guid userId,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        var key = $"{UserConnectionsKeyPrefix}{userId}";
        await _database.SetRemoveAsync(key, connectionId);
        
        // Check if user has no more connections
        var count = await _database.SetLengthAsync(key);
        if (count == 0)
        {
            await SetUserOfflineAsync(userId, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<string>> GetUserConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var key = $"{UserConnectionsKeyPrefix}{userId}";
        var members = await _database.SetMembersAsync(key);
        return members.Select(m => m.ToString()).ToList();
    }

    // Typing indicators
    public async Task SetTypingAsync(
        Guid userId,
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        var key = $"{TypingKeyPrefix}{groupId}";
        await _database.HashSetAsync(key, userId.ToString(), DateTime.UtcNow.ToString("O"));
        await _database.KeyExpireAsync(key, TimeSpan.FromMinutes(1));
    }

    public async Task<IReadOnlyList<Guid>> GetTypingUsersAsync(
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        var key = $"{TypingKeyPrefix}{groupId}";
        var entries = await _database.HashGetAllAsync(key);
        var cutoff = DateTime.UtcNow.AddSeconds(-5);
        
        var typingUsers = new List<Guid>();
        foreach (var entry in entries)
        {
            if (DateTime.TryParse(entry.Value.ToString(), out var timestamp) && timestamp > cutoff)
            {
                if (Guid.TryParse(entry.Name.ToString(), out var userId))
                {
                    typingUsers.Add(userId);
                }
            }
            else
            {
                // Clean up stale entries
                await _database.HashDeleteAsync(key, entry.Name);
            }
        }
        
        return typingUsers;
    }
}
