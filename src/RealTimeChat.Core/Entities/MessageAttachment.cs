using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a file attachment on a message
/// </summary>
public class MessageAttachment : BaseEntity
{
    public Guid? MessageId { get; set; }
    
    public Guid? DirectMessageId { get; set; }
    
    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(500)]
    public string FileUrl { get; set; } = string.Empty;
    
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;
    
    public long FileSize { get; set; }
    
    // For images/videos
    public int? Width { get; set; }
    
    public int? Height { get; set; }
    
    public int? Duration { get; set; } // In seconds for audio/video
    
    // Thumbnail for images/videos
    [MaxLength(500)]
    public string? ThumbnailUrl { get; set; }
    
    // Navigation properties
    public virtual Message? Message { get; set; }
    public virtual DirectMessage? DirectMessage { get; set; }
}
