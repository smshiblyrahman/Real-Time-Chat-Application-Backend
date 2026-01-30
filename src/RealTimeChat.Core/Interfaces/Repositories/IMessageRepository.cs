using RealTimeChat.Core.Entities;

namespace RealTimeChat.Core.Interfaces.Repositories;

public interface IMessageRepository : IRepository<Message>
{
    Task<IReadOnlyList<Message>> GetGroupMessagesAsync(
        Guid groupId,
        int skip = 0,
        int take = 50,
        DateTime? before = null,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<Message>> GetGroupMessagesAfterAsync(
        Guid groupId,
        DateTime after,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<Message>> SearchMessagesAsync(
        Guid groupId,
        string searchTerm,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<Message>> GetPinnedMessagesAsync(
        Guid groupId,
        CancellationToken cancellationToken = default);
    
    Task<Message?> GetWithAttachmentsAsync(
        Guid messageId,
        CancellationToken cancellationToken = default);
    
    Task<int> GetUnreadCountAsync(
        Guid groupId,
        Guid userId,
        DateTime lastReadAt,
        CancellationToken cancellationToken = default);
    
    Task MarkAsReadAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<Message?> GetMessageWithReactionsAsync(
        Guid messageId,
        CancellationToken cancellationToken = default);
}
