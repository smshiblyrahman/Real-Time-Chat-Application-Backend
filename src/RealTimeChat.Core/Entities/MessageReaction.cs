using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a reaction to a message
/// </summary>
public class MessageReaction : BaseEntity
{
    public Guid MessageId { get; set; }
    
    public Guid UserId { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string Emoji { get; set; } = string.Empty;
    
    // Navigation properties
    public virtual Message Message { get; set; } = null!;
    public virtual User User { get; set; } = null!;
}
