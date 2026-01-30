using RealTimeChat.Application.DTOs;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces;
using RealTimeChat.Core.Interfaces.Services;

namespace RealTimeChat.Application.Services;

public class PresenceService : IPresenceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public PresenceService(IUnitOfWork unitOfWork, ICacheService cacheService)
    {
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<bool> UserConnectedAsync(
        Guid userId, 
        string connectionId, 
        string? userAgent = null, 
        string? ipAddress = null, 
        CancellationToken cancellationToken = default)
    {
        // Store connection in database
        var connection = new UserConnection
        {
            UserId = userId,
            ConnectionId = connectionId,
            UserAgent = userAgent,
            IpAddress = ipAddress,
            ConnectedAt = DateTime.UtcNow,
            IsActive = true,
            DeviceType = ParseDeviceType(userAgent)
        };

        await _unitOfWork.Connections.AddConnectionAsync(connection, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Update Redis cache
        await _cacheService.AddConnectionAsync(userId, connectionId, cancellationToken);
        await _cacheService.SetUserOnlineAsync(userId, cancellationToken);

        // Update user status if was offline
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user != null && user.Status == UserStatus.Offline)
        {
            await _unitOfWork.Users.UpdateStatusAsync(userId, UserStatus.Online, cancellationToken);
            return true; // Status changed - need to notify
        }

        return false;
    }

    public async Task<bool> UserDisconnectedAsync(
        Guid userId, 
        string connectionId, 
        CancellationToken cancellationToken = default)
    {
        // Update database
        await _unitOfWork.Connections.RemoveConnectionAsync(connectionId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Update Redis cache
        await _cacheService.RemoveConnectionAsync(userId, connectionId, cancellationToken);

        // Check if user has any remaining connections
        var connections = await _cacheService.GetUserConnectionsAsync(userId, cancellationToken);
        if (!connections.Any())
        {
            await _cacheService.SetUserOfflineAsync(userId, cancellationToken);
            await _unitOfWork.Users.UpdateStatusAsync(userId, UserStatus.Offline, cancellationToken);
            await _unitOfWork.Users.UpdateLastSeenAsync(userId, cancellationToken);
            return true; // Status changed - need to notify
        }

        return false;
    }

    public async Task UpdateStatusAsync(
        Guid userId, 
        UserStatus status, 
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Users.UpdateStatusAsync(userId, status, cancellationToken);
        
        if (status == UserStatus.Offline)
        {
            await _cacheService.SetUserOfflineAsync(userId, cancellationToken);
        }
        else if (status != UserStatus.Invisible)
        {
            await _cacheService.SetUserOnlineAsync(userId, cancellationToken);
        }
    }

    public async Task<UserStatus> GetUserStatusAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            return UserStatus.Offline;

        // Check if user is connected
        var isOnline = await _cacheService.IsUserOnlineAsync(userId, cancellationToken);
        
        if (!isOnline && user.Status != UserStatus.Offline)
        {
            // User might have disconnected unexpectedly
            return UserStatus.Offline;
        }

        return user.Status;
    }

    public async Task<IReadOnlyList<Guid>> GetOnlineUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _cacheService.GetOnlineUsersAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetOnlineGroupMembersAsync(
        Guid groupId, 
        CancellationToken cancellationToken = default)
    {
        var members = await _unitOfWork.Groups.GetMembersAsync(groupId, 0, 1000, cancellationToken);
        var memberIds = members.Select(m => m.UserId).ToList();
        
        var onlineUsers = await _cacheService.GetOnlineUsersAsync(cancellationToken);
        
        return memberIds.Where(id => onlineUsers.Contains(id)).ToList();
    }

    public async Task<IReadOnlyList<string>> GetUserConnectionsAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        return await _cacheService.GetUserConnectionsAsync(userId, cancellationToken);
    }

    public async Task SetTypingAsync(
        Guid userId, 
        Guid groupId, 
        CancellationToken cancellationToken = default)
    {
        await _cacheService.SetTypingAsync(userId, groupId, cancellationToken);
    }

    public async Task<IReadOnlyList<UserDto>> GetTypingUsersAsync(
        Guid groupId, 
        CancellationToken cancellationToken = default)
    {
        var typingUserIds = await _cacheService.GetTypingUsersAsync(groupId, cancellationToken);
        var users = new List<UserDto>();

        foreach (var userId in typingUserIds)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
            if (user != null)
            {
                users.Add(new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    DisplayName = user.DisplayName,
                    AvatarUrl = user.AvatarUrl,
                    Status = user.Status
                });
            }
        }

        return users;
    }

    public async Task UpdateLastSeenAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Users.UpdateLastSeenAsync(userId, cancellationToken);
    }

    private static string? ParseDeviceType(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
            return null;

        userAgent = userAgent.ToLower();

        if (userAgent.Contains("mobile") || userAgent.Contains("android") || userAgent.Contains("iphone"))
            return "Mobile";
        if (userAgent.Contains("tablet") || userAgent.Contains("ipad"))
            return "Tablet";
        
        return "Desktop";
    }
}
