using RealTimeChat.Application.DTOs;

namespace RealTimeChat.Application.Services;

public interface IDirectMessageService
{
    Task<DirectMessageDto> SendMessageAsync(Guid senderId, Guid receiverId, SendDirectMessageRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DirectMessageDto>> GetConversationMessagesAsync(Guid userId, Guid otherUserId, int skip = 0, int take = 50, DateTime? before = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConversationDto>> GetUserConversationsAsync(Guid userId, int skip = 0, int take = 20, CancellationToken cancellationToken = default);
    Task MarkConversationAsReadAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default);
}
