using RealTimeChat.Core.Entities;

namespace RealTimeChat.Core.Interfaces.Repositories;

public interface IDirectMessageRepository : IRepository<DirectMessage>
{
    Task<IReadOnlyList<DirectMessage>> GetConversationMessagesAsync(
        Guid userId1,
        Guid userId2,
        int skip = 0,
        int take = 50,
        DateTime? before = null,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<DirectMessage>> GetConversationMessagesAfterAsync(
        Guid userId1,
        Guid userId2,
        DateTime after,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<(Guid UserId, DirectMessage LastMessage, int UnreadCount)>> 
        GetUserConversationsAsync(
            Guid userId,
            int skip = 0,
            int take = 20,
            CancellationToken cancellationToken = default);
    
    Task<int> GetUnreadCountAsync(
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken = default);
    
    Task MarkConversationAsReadAsync(
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken = default);
    
    string GenerateConversationId(Guid userId1, Guid userId2);
}
