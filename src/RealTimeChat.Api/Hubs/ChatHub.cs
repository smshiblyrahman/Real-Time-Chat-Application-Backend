using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Services;
using RealTimeChat.Core.Entities;
using System.Security.Claims;

namespace RealTimeChat.Api.Hubs;

/// <summary>
/// SignalR Hub for real-time chat functionality
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    private readonly IMessageService _messageService;
    private readonly IGroupService _groupService;
    private readonly IPresenceService _presenceService;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(
        IMessageService messageService,
        IGroupService groupService,
        IPresenceService presenceService,
        ILogger<ChatHub> logger)
    {
        _messageService = messageService;
        _groupService = groupService;
        _presenceService = presenceService;
        _logger = logger;
    }

    private Guid UserId => Guid.Parse(Context.User!.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    private string Username => Context.User!.FindFirst(ClaimTypes.Name)?.Value ?? "Unknown";

    /// <summary>
    /// Called when a client connects to the hub
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var userId = UserId;
        var connectionId = Context.ConnectionId;
        var userAgent = Context.GetHttpContext()?.Request.Headers["User-Agent"].ToString();
        var ipAddress = Context.GetHttpContext()?.Connection.RemoteIpAddress?.ToString();

        _logger.LogInformation("User {UserId} connected with connection {ConnectionId}", userId, connectionId);

        try
        {
            // Track the connection
            var statusChanged = await _presenceService.UserConnectedAsync(
                userId, connectionId, userAgent, ipAddress);

            // Join user's groups
            var groups = await _groupService.GetUserGroupsAsync(userId);
            foreach (var group in groups)
            {
                await Groups.AddToGroupAsync(connectionId, group.Id.ToString());
            }

            // Notify others if user just came online
            if (statusChanged)
            {
                await NotifyUserStatusChanged(userId, UserStatus.Online);
            }

            // Send online users list to the connected client
            var onlineUsers = await _presenceService.GetOnlineUsersAsync();
            await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in OnConnectedAsync for user {UserId}", userId);
            throw;
        }

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called when a client disconnects from the hub
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = UserId;
        var connectionId = Context.ConnectionId;

        _logger.LogInformation("User {UserId} disconnected from connection {ConnectionId}", userId, connectionId);

        try
        {
            var statusChanged = await _presenceService.UserDisconnectedAsync(userId, connectionId);

            if (statusChanged)
            {
                await NotifyUserStatusChanged(userId, UserStatus.Offline);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in OnDisconnectedAsync for user {UserId}", userId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Send a message to a group
    /// </summary>
    public async Task SendMessage(Guid groupId, SendMessageRequest request)
    {
        var userId = UserId;
        
        _logger.LogInformation("User {UserId} sending message to group {GroupId}", userId, groupId);

        try
        {
            var message = await _messageService.SendMessageAsync(groupId, userId, request);
            
            // Broadcast to all group members
            await Clients.Group(groupId.ToString()).SendAsync("ReceiveMessage", message);
            
            // Clear typing indicator
            await Clients.Group(groupId.ToString()).SendAsync("UserStoppedTyping", new { UserId = userId, GroupId = groupId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message from user {UserId} to group {GroupId}", userId, groupId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Edit an existing message
    /// </summary>
    public async Task EditMessage(Guid messageId, EditMessageRequest request)
    {
        var userId = UserId;
        
        try
        {
            var message = await _messageService.EditMessageAsync(messageId, userId, request);
            await Clients.Group(message.GroupId.ToString()).SendAsync("MessageEdited", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error editing message {MessageId} by user {UserId}", messageId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Delete a message
    /// </summary>
    public async Task DeleteMessage(Guid groupId, Guid messageId)
    {
        var userId = UserId;
        
        try
        {
            await _messageService.DeleteMessageAsync(messageId, userId);
            await Clients.Group(groupId.ToString()).SendAsync("MessageDeleted", new { MessageId = messageId, GroupId = groupId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting message {MessageId} by user {UserId}", messageId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Add a reaction to a message
    /// </summary>
    public async Task AddReaction(Guid groupId, Guid messageId, string emoji)
    {
        var userId = UserId;
        
        try
        {
            var message = await _messageService.AddReactionAsync(messageId, userId, emoji);
            await Clients.Group(groupId.ToString()).SendAsync("ReactionAdded", new 
            { 
                MessageId = messageId, 
                UserId = userId, 
                Emoji = emoji,
                Reactions = message.Reactions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding reaction to message {MessageId} by user {UserId}", messageId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Remove a reaction from a message
    /// </summary>
    public async Task RemoveReaction(Guid groupId, Guid messageId, string emoji)
    {
        var userId = UserId;
        
        try
        {
            await _messageService.RemoveReactionAsync(messageId, userId, emoji);
            await Clients.Group(groupId.ToString()).SendAsync("ReactionRemoved", new 
            { 
                MessageId = messageId, 
                UserId = userId, 
                Emoji = emoji 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing reaction from message {MessageId} by user {UserId}", messageId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Join a group
    /// </summary>
    public async Task JoinGroup(Guid groupId)
    {
        var userId = UserId;
        
        try
        {
            var member = await _groupService.JoinGroupAsync(groupId, userId);
            await Groups.AddToGroupAsync(Context.ConnectionId, groupId.ToString());
            
            // Notify group members
            await Clients.Group(groupId.ToString()).SendAsync("UserJoinedGroup", new 
            { 
                GroupId = groupId, 
                Member = member 
            });
            
            // Send confirmation to caller
            await Clients.Caller.SendAsync("JoinedGroup", groupId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error joining group {GroupId} by user {UserId}", groupId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Leave a group
    /// </summary>
    public async Task LeaveGroup(Guid groupId)
    {
        var userId = UserId;
        
        try
        {
            await _groupService.LeaveGroupAsync(groupId, userId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupId.ToString());
            
            // Notify group members
            await Clients.Group(groupId.ToString()).SendAsync("UserLeftGroup", new 
            { 
                GroupId = groupId, 
                UserId = userId 
            });
            
            // Send confirmation to caller
            await Clients.Caller.SendAsync("LeftGroup", groupId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leaving group {GroupId} by user {UserId}", groupId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Indicate that the user is typing
    /// </summary>
    public async Task StartTyping(Guid groupId)
    {
        var userId = UserId;
        
        await _presenceService.SetTypingAsync(userId, groupId);
        await Clients.GroupExcept(groupId.ToString(), Context.ConnectionId)
            .SendAsync("UserTyping", new 
            { 
                UserId = userId, 
                GroupId = groupId,
                Username = Username
            });
    }

    /// <summary>
    /// Indicate that the user stopped typing
    /// </summary>
    public async Task StopTyping(Guid groupId)
    {
        var userId = UserId;
        
        await Clients.GroupExcept(groupId.ToString(), Context.ConnectionId)
            .SendAsync("UserStoppedTyping", new 
            { 
                UserId = userId, 
                GroupId = groupId 
            });
    }

    /// <summary>
    /// Mark messages as read
    /// </summary>
    public async Task MarkAsRead(Guid groupId, Guid messageId)
    {
        var userId = UserId;
        
        try
        {
            await _messageService.MarkAsReadAsync(groupId, userId, messageId);
            
            // Notify the sender that the message was read
            await Clients.Group(groupId.ToString()).SendAsync("MessageRead", new 
            { 
                GroupId = groupId,
                MessageId = messageId, 
                UserId = userId,
                ReadAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking message {MessageId} as read by user {UserId}", messageId, userId);
        }
    }

    /// <summary>
    /// Update user status
    /// </summary>
    public async Task UpdateStatus(UserStatus status)
    {
        var userId = UserId;
        
        try
        {
            await _presenceService.UpdateStatusAsync(userId, status);
            await NotifyUserStatusChanged(userId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for user {UserId}", userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Get online members in a group
    /// </summary>
    public async Task GetOnlineGroupMembers(Guid groupId)
    {
        try
        {
            var onlineMembers = await _presenceService.GetOnlineGroupMembersAsync(groupId);
            await Clients.Caller.SendAsync("OnlineGroupMembers", new 
            { 
                GroupId = groupId, 
                OnlineUserIds = onlineMembers 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting online members for group {GroupId}", groupId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Pin a message
    /// </summary>
    public async Task PinMessage(Guid groupId, Guid messageId)
    {
        var userId = UserId;
        
        try
        {
            var message = await _messageService.PinMessageAsync(messageId, userId);
            await Clients.Group(groupId.ToString()).SendAsync("MessagePinned", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error pinning message {MessageId} by user {UserId}", messageId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Unpin a message
    /// </summary>
    public async Task UnpinMessage(Guid groupId, Guid messageId)
    {
        var userId = UserId;
        
        try
        {
            await _messageService.UnpinMessageAsync(messageId, userId);
            await Clients.Group(groupId.ToString()).SendAsync("MessageUnpinned", new 
            { 
                GroupId = groupId, 
                MessageId = messageId 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unpinning message {MessageId} by user {UserId}", messageId, userId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    private async Task NotifyUserStatusChanged(Guid userId, UserStatus status)
    {
        // Get user's groups and notify members
        var groups = await _groupService.GetUserGroupsAsync(userId);
        
        foreach (var group in groups)
        {
            await Clients.Group(group.Id.ToString()).SendAsync("UserStatusChanged", new 
            { 
                UserId = userId, 
                Status = status,
                LastSeenAt = status == UserStatus.Offline ? DateTime.UtcNow : (DateTime?)null
            });
        }
    }
}
