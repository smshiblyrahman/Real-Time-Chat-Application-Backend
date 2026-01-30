using RealTimeChat.Core.Entities;

namespace RealTimeChat.Application.DTOs;

public record GroupDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? AvatarUrl { get; init; }
    public GroupType Type { get; init; }
    public UserDto Owner { get; init; } = null!;
    public int MemberCount { get; init; }
    public DateTime CreatedAt { get; init; }
    public MessageDto? LastMessage { get; init; }
    public int UnreadCount { get; init; }
}

public record GroupDetailDto : GroupDto
{
    public IReadOnlyList<GroupMemberDto> Members { get; init; } = new List<GroupMemberDto>();
    public string? InviteCode { get; init; }
    public bool AllowMemberInvites { get; init; }
}

public record GroupMemberDto
{
    public Guid UserId { get; init; }
    public UserDto User { get; init; } = null!;
    public MemberRole Role { get; init; }
    public DateTime JoinedAt { get; init; }
    public bool IsMuted { get; init; }
}

public record CreateGroupRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 1)]
    public string Name { get; init; } = string.Empty;
    
    [System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Description { get; init; }
    
    public GroupType Type { get; init; } = GroupType.Public;
    
    public IReadOnlyList<Guid>? InitialMemberIds { get; init; }
}

public record UpdateGroupRequest
{
    [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 1)]
    public string? Name { get; init; }
    
    [System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Description { get; init; }
    
    [System.ComponentModel.DataAnnotations.Url]
    public string? AvatarUrl { get; init; }
    
    public bool? AllowMemberInvites { get; init; }
}

public record InviteMembersRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    public IReadOnlyList<Guid> UserIds { get; init; } = new List<Guid>();
}

public record UpdateMemberRoleRequest
{
    public MemberRole Role { get; init; }
}

public record JoinGroupByCodeRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    public string InviteCode { get; init; } = string.Empty;
}

public record GroupSearchRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MinLength(2)]
    public string SearchTerm { get; init; } = string.Empty;
    
    public int Skip { get; init; } = 0;
    public int Take { get; init; } = 20;
}
