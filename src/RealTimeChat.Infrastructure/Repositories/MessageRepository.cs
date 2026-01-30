using Microsoft.EntityFrameworkCore;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces.Repositories;
using RealTimeChat.Infrastructure.Data;

namespace RealTimeChat.Infrastructure.Repositories;

public class MessageRepository : Repository<Message>, IMessageRepository
{
    public MessageRepository(ChatDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Message>> GetGroupMessagesAsync(
        Guid groupId,
        int skip = 0,
        int take = 50,
        DateTime? before = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(m => m.Sender)
            .Include(m => m.Attachments)
            .Include(m => m.Reactions)
            .Include(m => m.ReplyToMessage)
                .ThenInclude(r => r!.Sender)
            .Where(m => m.GroupId == groupId);

        if (before.HasValue)
        {
            query = query.Where(m => m.CreatedAt < before.Value);
        }

        return await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Message>> GetGroupMessagesAfterAsync(
        Guid groupId,
        DateTime after,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(m => m.Sender)
            .Include(m => m.Attachments)
            .Where(m => m.GroupId == groupId && m.CreatedAt > after)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Message>> SearchMessagesAsync(
        Guid groupId,
        string searchTerm,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(m => m.Sender)
            .Where(m => m.GroupId == groupId && 
                       EF.Functions.ILike(m.Content, $"%{searchTerm}%"))
            .OrderByDescending(m => m.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Message>> GetPinnedMessagesAsync(
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(m => m.Sender)
            .Where(m => m.GroupId == groupId && m.IsPinned)
            .OrderByDescending(m => m.PinnedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Message?> GetWithAttachmentsAsync(
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(m => m.Attachments)
            .FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(
        Guid groupId,
        Guid userId,
        DateTime lastReadAt,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .CountAsync(m => m.GroupId == groupId && 
                            m.CreatedAt > lastReadAt && 
                            m.SenderId != userId,
                cancellationToken);
    }

    public async Task MarkAsReadAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var existingRead = await _context.MessageReads
            .FirstOrDefaultAsync(mr => mr.MessageId == messageId && mr.UserId == userId,
                cancellationToken);

        if (existingRead == null)
        {
            var readReceipt = new MessageRead
            {
                MessageId = messageId,
                UserId = userId,
                ReadAt = DateTime.UtcNow
            };
            
            await _context.MessageReads.AddAsync(readReceipt, cancellationToken);
        }
    }

    public async Task<Message?> GetMessageWithReactionsAsync(
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(m => m.Reactions)
                .ThenInclude(r => r.User)
            .FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);
    }
}
