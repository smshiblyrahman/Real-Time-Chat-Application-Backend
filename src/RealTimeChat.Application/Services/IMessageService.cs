using RealTimeChat.Application.DTOs;

namespace RealTimeChat.Application.Services;

public interface IMessageService
{
    Task<MessageDto> SendMessageAsync(
        Guid groupId, 
        Guid senderId, 
        SendMessageRequest request,
        CancellationToken cancellationToken = default);
    
    Task<MessageDto> EditMessageAsync(
        Guid messageId, 
        Guid userId, 
        EditMessageRequest request,
        CancellationToken cancellationToken = default);
    
    Task DeleteMessageAsync(
        Guid messageId, 
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<MessageDto>> GetGroupMessagesAsync(
        Guid groupId, 
        Guid userId,
        MessageHistoryRequest request,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<MessageDto>> SearchMessagesAsync(
        Guid groupId, 
        Guid userId,
        MessageSearchRequest request,
        CancellationToken cancellationToken = default);
    
    Task<MessageDto> PinMessageAsync(
        Guid messageId, 
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task UnpinMessageAsync(
        Guid messageId, 
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<MessageDto>> GetPinnedMessagesAsync(
        Guid groupId,
        CancellationToken cancellationToken = default);
    
    Task<MessageDto> AddReactionAsync(
        Guid messageId, 
        Guid userId, 
        string emoji,
        CancellationToken cancellationToken = default);
    
    Task RemoveReactionAsync(
        Guid messageId, 
        Guid userId, 
        string emoji,
        CancellationToken cancellationToken = default);
    
    Task MarkAsReadAsync(
        Guid groupId, 
        Guid userId, 
        Guid messageId,
        CancellationToken cancellationToken = default);
}
