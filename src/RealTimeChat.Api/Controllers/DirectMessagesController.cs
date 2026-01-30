using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Services;

namespace RealTimeChat.Api.Controllers;

/// <summary>
/// Direct message endpoints (REST API)
/// </summary>
[Authorize]
public class DirectMessagesController : BaseApiController
{
    private readonly IDirectMessageService _directMessageService;
    private readonly ILogger<DirectMessagesController> _logger;

    public DirectMessagesController(
        IDirectMessageService directMessageService,
        ILogger<DirectMessagesController> logger)
    {
        _directMessageService = directMessageService;
        _logger = logger;
    }

    /// <summary>
    /// Get all conversations for the current user
    /// </summary>
    [HttpGet("conversations")]
    [ProducesResponseType(typeof(IReadOnlyList<ConversationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> GetConversations(
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20)
    {
        var conversations = await _directMessageService.GetUserConversationsAsync(
            CurrentUserId, skip, take);
        return Ok(conversations);
    }

    /// <summary>
    /// Get messages in a conversation with another user
    /// </summary>
    [HttpGet("conversations/{userId:guid}")]
    [ProducesResponseType(typeof(IReadOnlyList<DirectMessageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DirectMessageDto>>> GetConversationMessages(
        Guid userId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        [FromQuery] DateTime? before = null)
    {
        var messages = await _directMessageService.GetConversationMessagesAsync(
            CurrentUserId, userId, skip, take, before);
        return Ok(messages);
    }

    /// <summary>
    /// Send a direct message to a user
    /// </summary>
    [HttpPost("send/{userId:guid}")]
    [ProducesResponseType(typeof(DirectMessageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DirectMessageDto>> SendDirectMessage(
        Guid userId,
        [FromBody] SendDirectMessageRequest request)
    {
        var message = await _directMessageService.SendMessageAsync(
            CurrentUserId, userId, request);
        return Ok(message);
    }

    /// <summary>
    /// Mark a conversation as read
    /// </summary>
    [HttpPost("conversations/{userId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAsRead(Guid userId)
    {
        await _directMessageService.MarkConversationAsReadAsync(CurrentUserId, userId);
        return Ok(new { message = "Conversation marked as read" });
    }

    /// <summary>
    /// Get unread count for a conversation
    /// </summary>
    [HttpGet("conversations/{userId:guid}/unread")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(Guid userId)
    {
        var count = await _directMessageService.GetUnreadCountAsync(CurrentUserId, userId);
        return Ok(new { unreadCount = count });
    }
}
