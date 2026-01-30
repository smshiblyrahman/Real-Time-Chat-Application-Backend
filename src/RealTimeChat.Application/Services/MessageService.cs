using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Exceptions;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces;

namespace RealTimeChat.Application.Services;

public class MessageService : IMessageService
{
    private readonly IUnitOfWork _unitOfWork;

    public MessageService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<MessageDto> SendMessageAsync(
        Guid groupId,
        Guid senderId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        // Verify user is a member of the group
        var membership = await _unitOfWork.Groups.GetMembershipAsync(groupId, senderId, cancellationToken);
        if (membership == null)
            throw new ForbiddenException("You are not a member of this group");

        if (membership.IsMuted && membership.MutedUntil > DateTime.UtcNow)
            throw new ForbiddenException("You are muted in this group");

        // Verify reply message exists if provided
        if (request.ReplyToMessageId.HasValue)
        {
            var replyMessage = await _unitOfWork.Messages.GetByIdAsync(
                request.ReplyToMessageId.Value, cancellationToken);
            if (replyMessage == null || replyMessage.GroupId != groupId)
                throw new NotFoundException("Reply message not found");
        }

        var message = new Message
        {
            GroupId = groupId,
            SenderId = senderId,
            Content = request.Content,
            Type = request.Type,
            ReplyToMessageId = request.ReplyToMessageId,
            CreatedBy = senderId
        };

        await _unitOfWork.Messages.AddAsync(message, cancellationToken);
        
        // Update member's last read
        membership.LastReadAt = DateTime.UtcNow;
        membership.LastReadMessageId = message.Id;
        
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Fetch the complete message with sender info
        var savedMessage = await _unitOfWork.Messages.GetByIdAsync(message.Id, cancellationToken);
        var sender = await _unitOfWork.Users.GetByIdAsync(senderId, cancellationToken);
        
        return MapToMessageDto(savedMessage!, sender!);
    }

    public async Task<MessageDto> EditMessageAsync(
        Guid messageId,
        Guid userId,
        EditMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var message = await _unitOfWork.Messages.GetByIdAsync(messageId, cancellationToken);
        if (message == null)
            throw new NotFoundException("Message not found");

        if (message.SenderId != userId)
            throw new ForbiddenException("You can only edit your own messages");

        if (message.Type != MessageType.Text)
            throw new ValidationException("Only text messages can be edited");

        message.Content = request.Content;
        message.IsEdited = true;
        message.EditedAt = DateTime.UtcNow;
        message.UpdatedBy = userId;

        await _unitOfWork.Messages.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var sender = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        return MapToMessageDto(message, sender!);
    }

    public async Task DeleteMessageAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var message = await _unitOfWork.Messages.GetByIdAsync(messageId, cancellationToken);
        if (message == null)
            throw new NotFoundException("Message not found");

        // Check if user is sender or has delete permission
        var membership = await _unitOfWork.Groups.GetMembershipAsync(message.GroupId, userId, cancellationToken);
        if (message.SenderId != userId && 
            (membership == null || membership.Role < MemberRole.Moderator))
        {
            throw new ForbiddenException("You don't have permission to delete this message");
        }

        message.IsDeleted = true;
        message.DeletedAt = DateTime.UtcNow;
        message.DeletedBy = userId;

        await _unitOfWork.Messages.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MessageDto>> GetGroupMessagesAsync(
        Guid groupId,
        Guid userId,
        MessageHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        // Verify user is a member
        if (!await _unitOfWork.Groups.IsMemberAsync(groupId, userId, cancellationToken))
            throw new ForbiddenException("You are not a member of this group");

        var messages = await _unitOfWork.Messages.GetGroupMessagesAsync(
            groupId, request.Skip, request.Take, request.Before, cancellationToken);

        return messages.Select(m => MapToMessageDto(m, m.Sender, userId)).ToList();
    }

    public async Task<IReadOnlyList<MessageDto>> SearchMessagesAsync(
        Guid groupId,
        Guid userId,
        MessageSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await _unitOfWork.Groups.IsMemberAsync(groupId, userId, cancellationToken))
            throw new ForbiddenException("You are not a member of this group");

        var messages = await _unitOfWork.Messages.SearchMessagesAsync(
            groupId, request.SearchTerm, request.Skip, request.Take, cancellationToken);

        return messages.Select(m => MapToMessageDto(m, m.Sender, userId)).ToList();
    }

    public async Task<MessageDto> PinMessageAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var message = await _unitOfWork.Messages.GetByIdAsync(messageId, cancellationToken);
        if (message == null)
            throw new NotFoundException("Message not found");

        var membership = await _unitOfWork.Groups.GetMembershipAsync(message.GroupId, userId, cancellationToken);
        if (membership == null || membership.Role < MemberRole.Moderator)
            throw new ForbiddenException("You don't have permission to pin messages");

        message.IsPinned = true;
        message.PinnedAt = DateTime.UtcNow;
        message.PinnedBy = userId;

        await _unitOfWork.Messages.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var sender = await _unitOfWork.Users.GetByIdAsync(message.SenderId, cancellationToken);
        return MapToMessageDto(message, sender!);
    }

    public async Task UnpinMessageAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var message = await _unitOfWork.Messages.GetByIdAsync(messageId, cancellationToken);
        if (message == null)
            throw new NotFoundException("Message not found");

        var membership = await _unitOfWork.Groups.GetMembershipAsync(message.GroupId, userId, cancellationToken);
        if (membership == null || membership.Role < MemberRole.Moderator)
            throw new ForbiddenException("You don't have permission to unpin messages");

        message.IsPinned = false;
        message.PinnedAt = null;
        message.PinnedBy = null;

        await _unitOfWork.Messages.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MessageDto>> GetPinnedMessagesAsync(
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        var messages = await _unitOfWork.Messages.GetPinnedMessagesAsync(groupId, cancellationToken);
        return messages.Select(m => MapToMessageDto(m, m.Sender)).ToList();
    }

    public async Task<MessageDto> AddReactionAsync(
        Guid messageId,
        Guid userId,
        string emoji,
        CancellationToken cancellationToken = default)
    {
        var message = await _unitOfWork.Messages.GetMessageWithReactionsAsync(messageId, cancellationToken);
        if (message == null)
            throw new NotFoundException("Message not found");

        // Check if user already reacted with this emoji
        var existingReaction = message.Reactions
            .FirstOrDefault(r => r.UserId == userId && r.Emoji == emoji);
        
        if (existingReaction != null)
            throw new ValidationException("You already reacted with this emoji");

        var reaction = new MessageReaction
        {
            MessageId = messageId,
            UserId = userId,
            Emoji = emoji
        };

        await _unitOfWork.Repository<MessageReaction>().AddAsync(reaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Refresh message with reactions
        message = await _unitOfWork.Messages.GetMessageWithReactionsAsync(messageId, cancellationToken);
        var sender = await _unitOfWork.Users.GetByIdAsync(message!.SenderId, cancellationToken);
        
        return MapToMessageDto(message, sender!, userId);
    }

    public async Task RemoveReactionAsync(
        Guid messageId,
        Guid userId,
        string emoji,
        CancellationToken cancellationToken = default)
    {
        var reaction = await _unitOfWork.Repository<MessageReaction>()
            .FirstOrDefaultAsync(r => r.MessageId == messageId && 
                                     r.UserId == userId && 
                                     r.Emoji == emoji, 
                cancellationToken);

        if (reaction == null)
            throw new NotFoundException("Reaction not found");

        await _unitOfWork.Repository<MessageReaction>().DeleteAsync(reaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAsReadAsync(
        Guid groupId,
        Guid userId,
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var membership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (membership == null)
            throw new ForbiddenException("You are not a member of this group");

        membership.LastReadAt = DateTime.UtcNow;
        membership.LastReadMessageId = messageId;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Also create individual read receipts
        await _unitOfWork.Messages.MarkAsReadAsync(messageId, userId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static MessageDto MapToMessageDto(Message message, User sender, Guid? currentUserId = null)
    {
        var reactions = message.Reactions?
            .GroupBy(r => r.Emoji)
            .Select(g => new ReactionGroupDto
            {
                Emoji = g.Key,
                Count = g.Count(),
                UserIds = g.Select(r => r.UserId).ToList(),
                HasReacted = currentUserId.HasValue && g.Any(r => r.UserId == currentUserId)
            })
            .ToList() ?? new List<ReactionGroupDto>();

        return new MessageDto
        {
            Id = message.Id,
            GroupId = message.GroupId,
            Sender = new UserDto
            {
                Id = sender.Id,
                Username = sender.Username,
                DisplayName = sender.DisplayName,
                AvatarUrl = sender.AvatarUrl,
                Status = sender.Status
            },
            Content = message.Content,
            Type = message.Type,
            ReplyTo = message.ReplyToMessage != null 
                ? MapToMessageDto(message.ReplyToMessage, message.ReplyToMessage.Sender)
                : null,
            IsEdited = message.IsEdited,
            EditedAt = message.EditedAt,
            IsPinned = message.IsPinned,
            CreatedAt = message.CreatedAt,
            Attachments = message.Attachments?.Select(a => new AttachmentDto
            {
                Id = a.Id,
                FileName = a.FileName,
                FileUrl = a.FileUrl,
                ContentType = a.ContentType,
                FileSize = a.FileSize,
                Width = a.Width,
                Height = a.Height,
                ThumbnailUrl = a.ThumbnailUrl
            }).ToList() ?? new List<AttachmentDto>(),
            Reactions = reactions
        };
    }
}
