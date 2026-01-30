using RealTimeChat.Core.Entities;

namespace RealTimeChat.Application.DTOs;

public record UserDto
{
    public Guid Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string? DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public string? Bio { get; init; }
    public UserStatus Status { get; init; }
    public DateTime? LastSeenAt { get; init; }
    public bool IsOnline { get; init; }
}

public record UserProfileDto : UserDto
{
    public string Email { get; init; } = string.Empty;
    public bool IsEmailVerified { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record UpdateProfileRequest
{
    [System.ComponentModel.DataAnnotations.StringLength(100)]
    public string? DisplayName { get; init; }
    
    [System.ComponentModel.DataAnnotations.StringLength(200)]
    public string? Bio { get; init; }
    
    [System.ComponentModel.DataAnnotations.Url]
    public string? AvatarUrl { get; init; }
}

public record UpdateStatusRequest
{
    public UserStatus Status { get; init; }
}

public record UserSearchResult
{
    public IReadOnlyList<UserDto> Users { get; init; } = new List<UserDto>();
    public int TotalCount { get; init; }
}
