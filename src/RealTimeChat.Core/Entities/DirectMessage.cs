using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a direct message between two users
/// </summary>
public class DirectMessage : AuditableEntity
{
    public Guid SenderId { get; set; }
    
    public Guid ReceiverId { get; set; }
    
    [Required]
    [MaxLength(4000)]
    public string Content { get; set; } = string.Empty;
    
    public MessageType Type { get; set; } = MessageType.Text;
    
    public Guid? ReplyToMessageId { get; set; }
    
    public bool IsEdited { get; set; } = false;
    
    public DateTime? EditedAt { get; set; }
    
    public bool IsReadByReceiver { get; set; } = false;
    
    public DateTime? ReadAt { get; set; }
    
    // Conversation identifier (sorted user IDs)
    public string ConversationId { get; set; } = string.Empty;
    
    // Navigation properties
    public virtual User Sender { get; set; } = null!;
    public virtual User Receiver { get; set; } = null!;
    public virtual DirectMessage? ReplyToMessage { get; set; }
    public virtual ICollection<DirectMessage> Replies { get; set; } = new List<DirectMessage>();
    public virtual ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
}
