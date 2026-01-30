using RealTimeChat.Core.Entities;

namespace RealTimeChat.Application.DTOs;

public record MessageDto
{
    public Guid Id { get; init; }
    public Guid GroupId { get; init; }
    public UserDto Sender { get; init; } = null!;
    public string Content { get; init; } = string.Empty;
    public MessageType Type { get; init; }
    public MessageDto? ReplyTo { get; init; }
    public bool IsEdited { get; init; }
    public DateTime? EditedAt { get; init; }
    public bool IsPinned { get; init; }
    public DateTime CreatedAt { get; init; }
    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = new List<AttachmentDto>();
    public IReadOnlyList<ReactionGroupDto> Reactions { get; init; } = new List<ReactionGroupDto>();
}

public record AttachmentDto
{
    public Guid Id { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string FileUrl { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public int? Width { get; init; }
    public int? Height { get; init; }
    public string? ThumbnailUrl { get; init; }
}

public record ReactionGroupDto
{
    public string Emoji { get; init; } = string.Empty;
    public int Count { get; init; }
    public IReadOnlyList<Guid> UserIds { get; init; } = new List<Guid>();
    public bool HasReacted { get; init; }
}

public record SendMessageRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(4000)]
    public string Content { get; init; } = string.Empty;
    
    public MessageType Type { get; init; } = MessageType.Text;
    
    public Guid? ReplyToMessageId { get; init; }
}

public record EditMessageRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(4000)]
    public string Content { get; init; } = string.Empty;
}

public record MessageHistoryRequest
{
    public int Skip { get; init; } = 0;
    public int Take { get; init; } = 50;
    public DateTime? Before { get; init; }
}

public record MessageSearchRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MinLength(2)]
    public string SearchTerm { get; init; } = string.Empty;
    
    public int Skip { get; init; } = 0;
    public int Take { get; init; } = 20;
}

public record AddReactionRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    public string Emoji { get; init; } = string.Empty;
}
