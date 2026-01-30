using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a message in a chat group
/// </summary>
public class Message : AuditableEntity
{
    public Guid GroupId { get; set; }
    
    public Guid SenderId { get; set; }
    
    [Required]
    [MaxLength(4000)]
    public string Content { get; set; } = string.Empty;
    
    public MessageType Type { get; set; } = MessageType.Text;
    
    public Guid? ReplyToMessageId { get; set; }
    
    public bool IsEdited { get; set; } = false;
    
    public DateTime? EditedAt { get; set; }
    
    public bool IsPinned { get; set; } = false;
    
    public DateTime? PinnedAt { get; set; }
    
    public Guid? PinnedBy { get; set; }
    
    // For system messages
    public string? SystemMessageType { get; set; }
    
    public string? SystemMessageData { get; set; }
    
    // Navigation properties
    public virtual ChatGroup Group { get; set; } = null!;
    public virtual User Sender { get; set; } = null!;
    public virtual Message? ReplyToMessage { get; set; }
    public virtual ICollection<Message> Replies { get; set; } = new List<Message>();
    public virtual ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
    public virtual ICollection<MessageReaction> Reactions { get; set; } = new List<MessageReaction>();
    public virtual ICollection<MessageRead> ReadReceipts { get; set; } = new List<MessageRead>();
}

public enum MessageType
{
    Text = 0,
    Image = 1,
    File = 2,
    Audio = 3,
    Video = 4,
    System = 5,
    Embed = 6
}
