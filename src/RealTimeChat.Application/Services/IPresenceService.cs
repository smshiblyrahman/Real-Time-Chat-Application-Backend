using RealTimeChat.Application.DTOs;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Application.Services;

public interface IPresenceService
{
    Task<bool> UserConnectedAsync(Guid userId, string connectionId, string? userAgent = null, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<bool> UserDisconnectedAsync(Guid userId, string connectionId, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(Guid userId, UserStatus status, CancellationToken cancellationToken = default);
    Task<UserStatus> GetUserStatusAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetOnlineUsersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetOnlineGroupMembersAsync(Guid groupId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetUserConnectionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetTypingAsync(Guid userId, Guid groupId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserDto>> GetTypingUsersAsync(Guid groupId, CancellationToken cancellationToken = default);
    Task UpdateLastSeenAsync(Guid userId, CancellationToken cancellationToken = default);
}
