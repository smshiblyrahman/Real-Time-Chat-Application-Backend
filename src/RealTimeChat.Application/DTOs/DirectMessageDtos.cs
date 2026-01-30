using RealTimeChat.Core.Entities;

namespace RealTimeChat.Application.DTOs;

public record DirectMessageDto
{
    public Guid Id { get; init; }
    public UserDto Sender { get; init; } = null!;
    public UserDto Receiver { get; init; } = null!;
    public string Content { get; init; } = string.Empty;
    public MessageType Type { get; init; }
    public DirectMessageDto? ReplyTo { get; init; }
    public bool IsEdited { get; init; }
    public DateTime? EditedAt { get; init; }
    public bool IsRead { get; init; }
    public DateTime? ReadAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = new List<AttachmentDto>();
}

public record ConversationDto
{
    public UserDto OtherUser { get; init; } = null!;
    public DirectMessageDto? LastMessage { get; init; }
    public int UnreadCount { get; init; }
}

public record SendDirectMessageRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(4000)]
    public string Content { get; init; } = string.Empty;
    
    public MessageType Type { get; init; } = MessageType.Text;
    
    public Guid? ReplyToMessageId { get; init; }
}
