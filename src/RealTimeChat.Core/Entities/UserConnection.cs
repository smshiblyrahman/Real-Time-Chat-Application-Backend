using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents an active SignalR connection for a user
/// </summary>
public class UserConnection : BaseEntity
{
    public Guid UserId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string ConnectionId { get; set; } = string.Empty;
    
    [MaxLength(100)]
    public string? UserAgent { get; set; }
    
    [MaxLength(50)]
    public string? IpAddress { get; set; }
    
    public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? DisconnectedAt { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    [MaxLength(50)]
    public string? DeviceType { get; set; }
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
}
