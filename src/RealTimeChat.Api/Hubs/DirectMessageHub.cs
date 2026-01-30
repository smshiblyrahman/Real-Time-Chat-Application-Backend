using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Services;
using System.Security.Claims;

namespace RealTimeChat.Api.Hubs;

/// <summary>
/// SignalR Hub for direct messaging between users
/// </summary>
[Authorize]
public class DirectMessageHub : Hub
{
    private readonly IDirectMessageService _directMessageService;
    private readonly IPresenceService _presenceService;
    private readonly ILogger<DirectMessageHub> _logger;

    public DirectMessageHub(
        IDirectMessageService directMessageService,
        IPresenceService presenceService,
        ILogger<DirectMessageHub> logger)
    {
        _directMessageService = directMessageService;
        _presenceService = presenceService;
        _logger = logger;
    }

    private Guid UserId => Guid.Parse(Context.User!.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    public override async Task OnConnectedAsync()
    {
        // Add user to their personal group for DM notifications
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{UserId}");
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Send a direct message to another user
    /// </summary>
    public async Task SendDirectMessage(Guid receiverId, SendDirectMessageRequest request)
    {
        var senderId = UserId;
        
        try
        {
            var message = await _directMessageService.SendMessageAsync(senderId, receiverId, request);
            
            // Send to sender
            await Clients.Group($"user:{senderId}").SendAsync("ReceiveDirectMessage", message);
            
            // Send to receiver
            await Clients.Group($"user:{receiverId}").SendAsync("ReceiveDirectMessage", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending DM from {SenderId} to {ReceiverId}", senderId, receiverId);
            await Clients.Caller.SendAsync("Error", new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Mark conversation as read
    /// </summary>
    public async Task MarkConversationAsRead(Guid otherUserId)
    {
        var userId = UserId;
        
        try
        {
            await _directMessageService.MarkConversationAsReadAsync(userId, otherUserId);
            
            // Notify the other user
            await Clients.Group($"user:{otherUserId}").SendAsync("ConversationRead", new 
            { 
                UserId = userId,
                ReadAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking conversation as read between {UserId} and {OtherUserId}", userId, otherUserId);
        }
    }

    /// <summary>
    /// Start typing indicator in DM
    /// </summary>
    public async Task StartTypingDM(Guid receiverId)
    {
        await Clients.Group($"user:{receiverId}").SendAsync("UserTypingDM", new 
        { 
            UserId = UserId 
        });
    }

    /// <summary>
    /// Stop typing indicator in DM
    /// </summary>
    public async Task StopTypingDM(Guid receiverId)
    {
        await Clients.Group($"user:{receiverId}").SendAsync("UserStoppedTypingDM", new 
        { 
            UserId = UserId 
        });
    }
}
