using Microsoft.EntityFrameworkCore;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces.Repositories;
using RealTimeChat.Infrastructure.Data;

namespace RealTimeChat.Infrastructure.Repositories;

public class DirectMessageRepository : Repository<DirectMessage>, IDirectMessageRepository
{
    public DirectMessageRepository(ChatDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<DirectMessage>> GetConversationMessagesAsync(
        Guid userId1,
        Guid userId2,
        int skip = 0,
        int take = 50,
        DateTime? before = null,
        CancellationToken cancellationToken = default)
    {
        var conversationId = GenerateConversationId(userId1, userId2);
        
        var query = _dbSet
            .Include(dm => dm.Sender)
            .Include(dm => dm.Receiver)
            .Include(dm => dm.Attachments)
            .Include(dm => dm.ReplyToMessage)
                .ThenInclude(r => r!.Sender)
            .Where(dm => dm.ConversationId == conversationId);

        if (before.HasValue)
        {
            query = query.Where(dm => dm.CreatedAt < before.Value);
        }

        return await query
            .OrderByDescending(dm => dm.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DirectMessage>> GetConversationMessagesAfterAsync(
        Guid userId1,
        Guid userId2,
        DateTime after,
        CancellationToken cancellationToken = default)
    {
        var conversationId = GenerateConversationId(userId1, userId2);
        
        return await _dbSet
            .Include(dm => dm.Sender)
            .Include(dm => dm.Receiver)
            .Include(dm => dm.Attachments)
            .Where(dm => dm.ConversationId == conversationId && dm.CreatedAt > after)
            .OrderBy(dm => dm.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<(Guid UserId, DirectMessage LastMessage, int UnreadCount)>> 
        GetUserConversationsAsync(
            Guid userId,
            int skip = 0,
            int take = 20,
            CancellationToken cancellationToken = default)
    {
        // Get all unique conversations for the user
        var conversations = await _dbSet
            .Include(dm => dm.Sender)
            .Include(dm => dm.Receiver)
            .Where(dm => dm.SenderId == userId || dm.ReceiverId == userId)
            .GroupBy(dm => dm.ConversationId)
            .Select(g => new
            {
                ConversationId = g.Key,
                LastMessage = g.OrderByDescending(dm => dm.CreatedAt).First(),
                UnreadCount = g.Count(dm => dm.ReceiverId == userId && !dm.IsReadByReceiver)
            })
            .OrderByDescending(c => c.LastMessage.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return conversations
            .Select(c => (
                UserId: c.LastMessage.SenderId == userId ? c.LastMessage.ReceiverId : c.LastMessage.SenderId,
                LastMessage: c.LastMessage,
                UnreadCount: c.UnreadCount
            ))
            .ToList();
    }

    public async Task<int> GetUnreadCountAsync(
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken = default)
    {
        var conversationId = GenerateConversationId(userId, otherUserId);
        
        return await _dbSet
            .CountAsync(dm => dm.ConversationId == conversationId && 
                             dm.ReceiverId == userId && 
                             !dm.IsReadByReceiver,
                cancellationToken);
    }

    public async Task MarkConversationAsReadAsync(
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken = default)
    {
        var conversationId = GenerateConversationId(userId, otherUserId);
        
        await _dbSet
            .Where(dm => dm.ConversationId == conversationId && 
                        dm.ReceiverId == userId && 
                        !dm.IsReadByReceiver)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(dm => dm.IsReadByReceiver, true)
                .SetProperty(dm => dm.ReadAt, DateTime.UtcNow),
                cancellationToken);
    }

    public string GenerateConversationId(Guid userId1, Guid userId2)
    {
        // Sort the GUIDs to ensure consistency
        var sorted = new[] { userId1, userId2 }.OrderBy(g => g).ToArray();
        return $"{sorted[0]}_{sorted[1]}";
    }
}
