namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents membership of a user in a chat group
/// </summary>
public class GroupMember : BaseEntity
{
    public Guid GroupId { get; set; }
    public Guid UserId { get; set; }
    
    public MemberRole Role { get; set; } = MemberRole.Member;
    
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    
    public Guid? InvitedBy { get; set; }
    
    public bool IsMuted { get; set; } = false;
    
    public DateTime? MutedUntil { get; set; }
    
    public DateTime? LastReadAt { get; set; }
    
    public Guid? LastReadMessageId { get; set; }
    
    public bool NotificationsEnabled { get; set; } = true;
    
    // Navigation properties
    public virtual ChatGroup Group { get; set; } = null!;
    public virtual User User { get; set; } = null!;
    public virtual User? InvitedByUser { get; set; }
    public virtual Message? LastReadMessage { get; set; }
}

public enum MemberRole
{
    Member = 0,
    Moderator = 1,
    Admin = 2,
    Owner = 3
}
