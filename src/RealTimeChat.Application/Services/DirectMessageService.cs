using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Exceptions;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces;
using RealTimeChat.Core.Interfaces.Services;

namespace RealTimeChat.Application.Services;

public class DirectMessageService : IDirectMessageService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public DirectMessageService(IUnitOfWork unitOfWork, ICacheService cacheService)
    {
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<DirectMessageDto> SendMessageAsync(
        Guid senderId, 
        Guid receiverId, 
        SendDirectMessageRequest request, 
        CancellationToken cancellationToken = default)
    {
        if (senderId == receiverId)
            throw new ValidationException("You cannot send a message to yourself");

        var receiver = await _unitOfWork.Users.GetByIdAsync(receiverId, cancellationToken);
        if (receiver == null)
            throw new NotFoundException("Receiver not found");

        // Check if blocked
        if (await _unitOfWork.Users.IsBlockedAsync(senderId, receiverId, cancellationToken))
            throw new ForbiddenException("You cannot send messages to this user");

        var conversationId = _unitOfWork.DirectMessages.GenerateConversationId(senderId, receiverId);

        var message = new DirectMessage
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            Content = request.Content,
            Type = request.Type,
            ReplyToMessageId = request.ReplyToMessageId,
            ConversationId = conversationId,
            CreatedBy = senderId
        };

        await _unitOfWork.DirectMessages.AddAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var sender = await _unitOfWork.Users.GetByIdAsync(senderId, cancellationToken);
        
        return MapToDirectMessageDto(message, sender!, receiver);
    }

    public async Task<IReadOnlyList<DirectMessageDto>> GetConversationMessagesAsync(
        Guid userId, 
        Guid otherUserId, 
        int skip = 0, 
        int take = 50, 
        DateTime? before = null, 
        CancellationToken cancellationToken = default)
    {
        var messages = await _unitOfWork.DirectMessages.GetConversationMessagesAsync(
            userId, otherUserId, skip, take, before, cancellationToken);

        return messages.Select(m => MapToDirectMessageDto(m, m.Sender, m.Receiver)).ToList();
    }

    public async Task<IReadOnlyList<ConversationDto>> GetUserConversationsAsync(
        Guid userId, 
        int skip = 0, 
        int take = 20, 
        CancellationToken cancellationToken = default)
    {
        var conversations = await _unitOfWork.DirectMessages.GetUserConversationsAsync(
            userId, skip, take, cancellationToken);

        var onlineUsers = await _cacheService.GetOnlineUsersAsync(cancellationToken);
        var result = new List<ConversationDto>();

        foreach (var (otherUserId, lastMessage, unreadCount) in conversations)
        {
            var otherUser = await _unitOfWork.Users.GetByIdAsync(otherUserId, cancellationToken);
            if (otherUser == null) continue;

            result.Add(new ConversationDto
            {
                OtherUser = new UserDto
                {
                    Id = otherUser.Id,
                    Username = otherUser.Username,
                    DisplayName = otherUser.DisplayName,
                    AvatarUrl = otherUser.AvatarUrl,
                    Status = otherUser.Status,
                    LastSeenAt = otherUser.LastSeenAt,
                    IsOnline = onlineUsers.Contains(otherUser.Id)
                },
                LastMessage = MapToDirectMessageDto(lastMessage, lastMessage.Sender, lastMessage.Receiver),
                UnreadCount = unreadCount
            });
        }

        return result;
    }

    public async Task MarkConversationAsReadAsync(
        Guid userId, 
        Guid otherUserId, 
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.DirectMessages.MarkConversationAsReadAsync(userId, otherUserId, cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(
        Guid userId, 
        Guid otherUserId, 
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.DirectMessages.GetUnreadCountAsync(userId, otherUserId, cancellationToken);
    }

    private static DirectMessageDto MapToDirectMessageDto(DirectMessage message, User sender, User receiver)
    {
        return new DirectMessageDto
        {
            Id = message.Id,
            Sender = new UserDto
            {
                Id = sender.Id,
                Username = sender.Username,
                DisplayName = sender.DisplayName,
                AvatarUrl = sender.AvatarUrl,
                Status = sender.Status
            },
            Receiver = new UserDto
            {
                Id = receiver.Id,
                Username = receiver.Username,
                DisplayName = receiver.DisplayName,
                AvatarUrl = receiver.AvatarUrl,
                Status = receiver.Status
            },
            Content = message.Content,
            Type = message.Type,
            ReplyTo = message.ReplyToMessage != null 
                ? MapToDirectMessageDto(message.ReplyToMessage, message.ReplyToMessage.Sender, message.ReplyToMessage.Receiver)
                : null,
            IsEdited = message.IsEdited,
            EditedAt = message.EditedAt,
            IsRead = message.IsReadByReceiver,
            ReadAt = message.ReadAt,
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
            }).ToList() ?? new List<AttachmentDto>()
        };
    }
}
