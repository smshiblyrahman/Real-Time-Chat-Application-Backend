using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Custom roles within a group with specific permissions
/// </summary>
public class GroupRole : BaseEntity
{
    public Guid GroupId { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(10)]
    public string? Color { get; set; }
    
    public int Position { get; set; }
    
    // Permissions
    public bool CanSendMessages { get; set; } = true;
    public bool CanDeleteMessages { get; set; } = false;
    public bool CanPinMessages { get; set; } = false;
    public bool CanKickMembers { get; set; } = false;
    public bool CanBanMembers { get; set; } = false;
    public bool CanInviteMembers { get; set; } = true;
    public bool CanManageRoles { get; set; } = false;
    public bool CanManageGroup { get; set; } = false;
    
    // Navigation properties
    public virtual ChatGroup Group { get; set; } = null!;
}
