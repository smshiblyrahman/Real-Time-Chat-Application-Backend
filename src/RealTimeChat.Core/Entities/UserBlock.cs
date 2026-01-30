namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a user blocking another user
/// </summary>
public class UserBlock : BaseEntity
{
    public Guid BlockerId { get; set; }
    
    public Guid BlockedUserId { get; set; }
    
    public string? Reason { get; set; }
    
    // Navigation properties
    public virtual User Blocker { get; set; } = null!;
    public virtual User BlockedUser { get; set; } = null!;
}
