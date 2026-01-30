using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Exceptions;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces;
using RealTimeChat.Core.Interfaces.Services;

namespace RealTimeChat.Application.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public UserService(IUnitOfWork unitOfWork, ICacheService cacheService)
    {
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<UserProfileDto> GetUserProfileAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            throw new NotFoundException("User not found");

        var isOnline = await _cacheService.IsUserOnlineAsync(userId, cancellationToken);

        return new UserProfileDto
        {
            Id = user.Id,
            Username = user.Username,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            Status = user.Status,
            LastSeenAt = user.LastSeenAt,
            IsOnline = isOnline,
            Email = user.Email,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserDto> GetUserAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            throw new NotFoundException("User not found");

        var isOnline = await _cacheService.IsUserOnlineAsync(userId, cancellationToken);

        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            Status = user.Status,
            LastSeenAt = user.LastSeenAt,
            IsOnline = isOnline
        };
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        Guid userId, 
        UpdateProfileRequest request, 
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            throw new NotFoundException("User not found");

        if (request.DisplayName != null)
            user.DisplayName = request.DisplayName;
        if (request.Bio != null)
            user.Bio = request.Bio;
        if (request.AvatarUrl != null)
            user.AvatarUrl = request.AvatarUrl;

        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = userId;

        await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetUserProfileAsync(userId, cancellationToken);
    }

    public async Task<UserSearchResult> SearchUsersAsync(
        string searchTerm, 
        int skip = 0, 
        int take = 20, 
        CancellationToken cancellationToken = default)
    {
        var users = await _unitOfWork.Users.SearchUsersAsync(searchTerm, skip, take, cancellationToken);
        var onlineUsers = await _cacheService.GetOnlineUsersAsync(cancellationToken);
        
        var totalCount = await _unitOfWork.Users.CountAsync(
            u => u.Username.ToLower().Contains(searchTerm.ToLower()) ||
                 (u.DisplayName != null && u.DisplayName.ToLower().Contains(searchTerm.ToLower())),
            cancellationToken);

        return new UserSearchResult
        {
            Users = users.Select(u => new UserDto
            {
                Id = u.Id,
                Username = u.Username,
                DisplayName = u.DisplayName,
                AvatarUrl = u.AvatarUrl,
                Bio = u.Bio,
                Status = u.Status,
                LastSeenAt = u.LastSeenAt,
                IsOnline = onlineUsers.Contains(u.Id)
            }).ToList(),
            TotalCount = totalCount
        };
    }

    public async Task BlockUserAsync(
        Guid userId, 
        Guid targetUserId, 
        CancellationToken cancellationToken = default)
    {
        if (userId == targetUserId)
            throw new ValidationException("You cannot block yourself");

        var targetUser = await _unitOfWork.Users.GetByIdAsync(targetUserId, cancellationToken);
        if (targetUser == null)
            throw new NotFoundException("User not found");

        var existingBlock = await _unitOfWork.Repository<UserBlock>()
            .FirstOrDefaultAsync(b => b.BlockerId == userId && b.BlockedUserId == targetUserId, cancellationToken);

        if (existingBlock != null)
            throw new ValidationException("User is already blocked");

        var block = new UserBlock
        {
            BlockerId = userId,
            BlockedUserId = targetUserId
        };

        await _unitOfWork.Repository<UserBlock>().AddAsync(block, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task UnblockUserAsync(
        Guid userId, 
        Guid targetUserId, 
        CancellationToken cancellationToken = default)
    {
        var block = await _unitOfWork.Repository<UserBlock>()
            .FirstOrDefaultAsync(b => b.BlockerId == userId && b.BlockedUserId == targetUserId, cancellationToken);

        if (block == null)
            throw new NotFoundException("Block not found");

        await _unitOfWork.Repository<UserBlock>().DeleteAsync(block, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserDto>> GetBlockedUsersAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var blocks = await _unitOfWork.Repository<UserBlock>()
            .GetAsync(b => b.BlockerId == userId, cancellationToken);

        var users = new List<UserDto>();
        foreach (var block in blocks)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(block.BlockedUserId, cancellationToken);
            if (user != null)
            {
                users.Add(new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    DisplayName = user.DisplayName,
                    AvatarUrl = user.AvatarUrl,
                    Status = user.Status
                });
            }
        }

        return users;
    }
}
