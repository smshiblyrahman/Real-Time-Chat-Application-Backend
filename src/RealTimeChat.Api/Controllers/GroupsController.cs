using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Services;

namespace RealTimeChat.Api.Controllers;

/// <summary>
/// Group management endpoints
/// </summary>
[Authorize]
public class GroupsController : BaseApiController
{
    private readonly IGroupService _groupService;
    private readonly IMessageService _messageService;
    private readonly ILogger<GroupsController> _logger;

    public GroupsController(
        IGroupService groupService,
        IMessageService messageService,
        ILogger<GroupsController> logger)
    {
        _groupService = groupService;
        _messageService = messageService;
        _logger = logger;
    }

    /// <summary>
    /// Get all groups the current user belongs to
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GroupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GroupDto>>> GetMyGroups()
    {
        var groups = await _groupService.GetUserGroupsAsync(CurrentUserId);
        return Ok(groups);
    }

    /// <summary>
    /// Create a new group
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(GroupDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GroupDetailDto>> CreateGroup([FromBody] CreateGroupRequest request)
    {
        var group = await _groupService.CreateGroupAsync(CurrentUserId, request);
        
        _logger.LogInformation("Group created: {GroupId} by user {UserId}", group.Id, CurrentUserId);
        
        return CreatedAtAction(nameof(GetGroup), new { groupId = group.Id }, group);
    }

    /// <summary>
    /// Get group details
    /// </summary>
    [HttpGet("{groupId:guid}")]
    [ProducesResponseType(typeof(GroupDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDetailDto>> GetGroup(Guid groupId)
    {
        var group = await _groupService.GetGroupAsync(groupId, CurrentUserId);
        return Ok(group);
    }

    /// <summary>
    /// Update group settings
    /// </summary>
    [HttpPut("{groupId:guid}")]
    [ProducesResponseType(typeof(GroupDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDetailDto>> UpdateGroup(Guid groupId, [FromBody] UpdateGroupRequest request)
    {
        var group = await _groupService.UpdateGroupAsync(groupId, CurrentUserId, request);
        return Ok(group);
    }

    /// <summary>
    /// Delete a group
    /// </summary>
    [HttpDelete("{groupId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteGroup(Guid groupId)
    {
        await _groupService.DeleteGroupAsync(groupId, CurrentUserId);
        
        _logger.LogInformation("Group deleted: {GroupId} by user {UserId}", groupId, CurrentUserId);
        
        return NoContent();
    }

    /// <summary>
    /// Search for public groups
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<GroupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GroupDto>>> SearchGroups([FromQuery] GroupSearchRequest request)
    {
        var groups = await _groupService.SearchGroupsAsync(request);
        return Ok(groups);
    }

    /// <summary>
    /// Join a public group
    /// </summary>
    [HttpPost("{groupId:guid}/join")]
    [ProducesResponseType(typeof(GroupMemberDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GroupMemberDto>> JoinGroup(Guid groupId)
    {
        var member = await _groupService.JoinGroupAsync(groupId, CurrentUserId);
        return Ok(member);
    }

    /// <summary>
    /// Join a group using an invite code
    /// </summary>
    [HttpPost("join-by-code")]
    [ProducesResponseType(typeof(GroupMemberDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupMemberDto>> JoinGroupByCode([FromBody] JoinGroupByCodeRequest request)
    {
        var member = await _groupService.JoinGroupByCodeAsync(CurrentUserId, request);
        return Ok(member);
    }

    /// <summary>
    /// Leave a group
    /// </summary>
    [HttpPost("{groupId:guid}/leave")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LeaveGroup(Guid groupId)
    {
        await _groupService.LeaveGroupAsync(groupId, CurrentUserId);
        return NoContent();
    }

    /// <summary>
    /// Get group members
    /// </summary>
    [HttpGet("{groupId:guid}/members")]
    [ProducesResponseType(typeof(IReadOnlyList<GroupMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<GroupMemberDto>>> GetMembers(
        Guid groupId, 
        [FromQuery] int skip = 0, 
        [FromQuery] int take = 50)
    {
        var members = await _groupService.GetMembersAsync(groupId, CurrentUserId, skip, take);
        return Ok(members);
    }

    /// <summary>
    /// Invite users to the group
    /// </summary>
    [HttpPost("{groupId:guid}/invite")]
    [ProducesResponseType(typeof(IReadOnlyList<GroupMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<GroupMemberDto>>> InviteMembers(
        Guid groupId, 
        [FromBody] InviteMembersRequest request)
    {
        var members = await _groupService.InviteMembersAsync(groupId, CurrentUserId, request);
        return Ok(members);
    }

    /// <summary>
    /// Remove a member from the group
    /// </summary>
    [HttpDelete("{groupId:guid}/members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoveMember(Guid groupId, Guid userId)
    {
        await _groupService.RemoveMemberAsync(groupId, CurrentUserId, userId);
        return NoContent();
    }

    /// <summary>
    /// Update a member's role
    /// </summary>
    [HttpPut("{groupId:guid}/members/{userId:guid}/role")]
    [ProducesResponseType(typeof(GroupMemberDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GroupMemberDto>> UpdateMemberRole(
        Guid groupId, 
        Guid userId, 
        [FromBody] UpdateMemberRoleRequest request)
    {
        var member = await _groupService.UpdateMemberRoleAsync(groupId, CurrentUserId, userId, request);
        return Ok(member);
    }

    /// <summary>
    /// Generate a new invite code
    /// </summary>
    [HttpPost("{groupId:guid}/invite-code")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GenerateInviteCode(Guid groupId)
    {
        var code = await _groupService.GenerateInviteCodeAsync(groupId, CurrentUserId);
        return Ok(new { inviteCode = code });
    }

    /// <summary>
    /// Revoke the current invite code
    /// </summary>
    [HttpDelete("{groupId:guid}/invite-code")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RevokeInviteCode(Guid groupId)
    {
        await _groupService.RevokeInviteCodeAsync(groupId, CurrentUserId);
        return NoContent();
    }
}
