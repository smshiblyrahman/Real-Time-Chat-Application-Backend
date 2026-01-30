using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a chat application user
/// </summary>
public class User : AuditableEntity
{
    [Required]
    [MaxLength(50)]
    public string Username { get; set; } = string.Empty;
    
    [Required]
    [EmailAddress]
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    public string PasswordHash { get; set; } = string.Empty;
    
    [MaxLength(100)]
    public string? DisplayName { get; set; }
    
    [MaxLength(500)]
    public string? AvatarUrl { get; set; }
    
    [MaxLength(200)]
    public string? Bio { get; set; }
    
    public UserStatus Status { get; set; } = UserStatus.Offline;
    
    public DateTime? LastSeenAt { get; set; }
    
    public bool IsEmailVerified { get; set; } = false;
    
    public DateTime? EmailVerifiedAt { get; set; }
    
    // Navigation properties
    public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
    public virtual ICollection<GroupMember> GroupMemberships { get; set; } = new List<GroupMember>();
    public virtual ICollection<UserConnection> Connections { get; set; } = new List<UserConnection>();
    public virtual ICollection<UserBlock> BlockedUsers { get; set; } = new List<UserBlock>();
    public virtual ICollection<UserBlock> BlockedByUsers { get; set; } = new List<UserBlock>();
    public virtual ICollection<DirectMessage> SentDirectMessages { get; set; } = new List<DirectMessage>();
    public virtual ICollection<DirectMessage> ReceivedDirectMessages { get; set; } = new List<DirectMessage>();
}

public enum UserStatus
{
    Offline = 0,
    Online = 1,
    Away = 2,
    DoNotDisturb = 3,
    Invisible = 4
}
