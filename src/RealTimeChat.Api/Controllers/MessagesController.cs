using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Services;

namespace RealTimeChat.Api.Controllers;

/// <summary>
/// Message management endpoints (REST API for history)
/// </summary>
[Authorize]
[Route("api/groups/{groupId:guid}/[controller]")]
public class MessagesController : BaseApiController
{
    private readonly IMessageService _messageService;
    private readonly ILogger<MessagesController> _logger;

    public MessagesController(IMessageService messageService, ILogger<MessagesController> logger)
    {
        _messageService = messageService;
        _logger = logger;
    }

    /// <summary>
    /// Get message history for a group
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetMessages(
        Guid groupId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        [FromQuery] DateTime? before = null)
    {
        var request = new MessageHistoryRequest
        {
            Skip = skip,
            Take = Math.Min(take, 100), // Limit to 100
            Before = before
        };
        
        var messages = await _messageService.GetGroupMessagesAsync(groupId, CurrentUserId, request);
        return Ok(messages);
    }

    /// <summary>
    /// Search messages in a group
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<MessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> SearchMessages(
        Guid groupId,
        [FromQuery] string searchTerm,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20)
    {
        var request = new MessageSearchRequest
        {
            SearchTerm = searchTerm,
            Skip = skip,
            Take = Math.Min(take, 50)
        };
        
        var messages = await _messageService.SearchMessagesAsync(groupId, CurrentUserId, request);
        return Ok(messages);
    }

    /// <summary>
    /// Get pinned messages in a group
    /// </summary>
    [HttpGet("pinned")]
    [ProducesResponseType(typeof(IReadOnlyList<MessageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetPinnedMessages(Guid groupId)
    {
        var messages = await _messageService.GetPinnedMessagesAsync(groupId);
        return Ok(messages);
    }
}
