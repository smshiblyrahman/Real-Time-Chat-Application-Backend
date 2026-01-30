using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Services;

namespace RealTimeChat.Api.Controllers;

/// <summary>
/// User management endpoints
/// </summary>
[Authorize]
public class UsersController : BaseApiController
{
    private readonly IUserService _userService;
    private readonly IPresenceService _presenceService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        IUserService userService,
        IPresenceService presenceService,
        ILogger<UsersController> logger)
    {
        _userService = userService;
        _presenceService = presenceService;
        _logger = logger;
    }

    /// <summary>
    /// Get current user's profile
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileDto>> GetCurrentUser()
    {
        var user = await _userService.GetUserProfileAsync(CurrentUserId);
        return Ok(user);
    }

    /// <summary>
    /// Update current user's profile
    /// </summary>
    [HttpPut("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var user = await _userService.UpdateProfileAsync(CurrentUserId, request);
        return Ok(user);
    }

    /// <summary>
    /// Update current user's status
    /// </summary>
    [HttpPut("me/status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatus([FromBody] UpdateStatusRequest request)
    {
        await _presenceService.UpdateStatusAsync(CurrentUserId, request.Status);
        return Ok(new { status = request.Status });
    }

    /// <summary>
    /// Get a user's public profile
    /// </summary>
    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetUser(Guid userId)
    {
        var user = await _userService.GetUserAsync(userId);
        return Ok(user);
    }

    /// <summary>
    /// Search for users
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(UserSearchResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserSearchResult>> SearchUsers(
        [FromQuery] string searchTerm,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20)
    {
        var result = await _userService.SearchUsersAsync(searchTerm, skip, take);
        return Ok(result);
    }

    /// <summary>
    /// Block a user
    /// </summary>
    [HttpPost("{userId:guid}/block")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BlockUser(Guid userId)
    {
        await _userService.BlockUserAsync(CurrentUserId, userId);
        return Ok(new { message = "User blocked successfully" });
    }

    /// <summary>
    /// Unblock a user
    /// </summary>
    [HttpDelete("{userId:guid}/block")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UnblockUser(Guid userId)
    {
        await _userService.UnblockUserAsync(CurrentUserId, userId);
        return Ok(new { message = "User unblocked successfully" });
    }

    /// <summary>
    /// Get blocked users
    /// </summary>
    [HttpGet("blocked")]
    [ProducesResponseType(typeof(IReadOnlyList<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetBlockedUsers()
    {
        var users = await _userService.GetBlockedUsersAsync(CurrentUserId);
        return Ok(users);
    }
}
