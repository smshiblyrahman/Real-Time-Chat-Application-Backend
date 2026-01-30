using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a chat group/channel
/// </summary>
public class ChatGroup : AuditableEntity
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(500)]
    public string? Description { get; set; }
    
    [MaxLength(500)]
    public string? AvatarUrl { get; set; }
    
    public GroupType Type { get; set; } = GroupType.Public;
    
    public Guid OwnerId { get; set; }
    
    public int MaxMembers { get; set; } = 1000;
    
    public bool IsArchived { get; set; } = false;
    
    public DateTime? ArchivedAt { get; set; }
    
    // Invite settings
    public string? InviteCode { get; set; }
    
    public DateTime? InviteCodeExpiresAt { get; set; }
    
    public bool AllowMemberInvites { get; set; } = true;
    
    // Navigation properties
    public virtual User Owner { get; set; } = null!;
    public virtual ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
    public virtual ICollection<GroupRole> Roles { get; set; } = new List<GroupRole>();
}

public enum GroupType
{
    Public = 0,
    Private = 1,
    Secret = 2
}
