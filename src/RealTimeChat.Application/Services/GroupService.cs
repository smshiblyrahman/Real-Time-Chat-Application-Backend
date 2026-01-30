using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Exceptions;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces;
using RealTimeChat.Core.Interfaces.Services;

namespace RealTimeChat.Application.Services;

public class GroupService : IGroupService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public GroupService(IUnitOfWork unitOfWork, ICacheService cacheService)
    {
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<GroupDetailDto> CreateGroupAsync(
        Guid userId, 
        CreateGroupRequest request, 
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            throw new NotFoundException("User not found");

        var group = new ChatGroup
        {
            Name = request.Name,
            Description = request.Description,
            Type = request.Type,
            OwnerId = userId,
            CreatedBy = userId
        };

        await _unitOfWork.Groups.AddAsync(group, cancellationToken);

        // Add owner as a member with Owner role
        var ownerMember = new GroupMember
        {
            GroupId = group.Id,
            UserId = userId,
            Role = MemberRole.Owner,
            JoinedAt = DateTime.UtcNow
        };
        await _unitOfWork.Groups.AddMemberAsync(ownerMember, cancellationToken);

        // Add initial members if provided
        if (request.InitialMemberIds?.Any() == true)
        {
            foreach (var memberId in request.InitialMemberIds.Where(id => id != userId))
            {
                var memberUser = await _unitOfWork.Users.GetByIdAsync(memberId, cancellationToken);
                if (memberUser != null)
                {
                    var member = new GroupMember
                    {
                        GroupId = group.Id,
                        UserId = memberId,
                        Role = MemberRole.Member,
                        JoinedAt = DateTime.UtcNow,
                        InvitedBy = userId
                    };
                    await _unitOfWork.Groups.AddMemberAsync(member, cancellationToken);
                }
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetGroupAsync(group.Id, userId, cancellationToken);
    }

    public async Task<GroupDetailDto> GetGroupAsync(
        Guid groupId, 
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetWithMembersAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        // Check if user can view the group
        var isMember = group.Members.Any(m => m.UserId == userId);
        if (group.Type == GroupType.Secret && !isMember)
            throw new ForbiddenException("You don't have access to this group");

        var membership = group.Members.FirstOrDefault(m => m.UserId == userId);
        var memberCount = await _unitOfWork.Groups.GetMemberCountAsync(groupId, cancellationToken);

        return new GroupDetailDto
        {
            Id = group.Id,
            Name = group.Name,
            Description = group.Description,
            AvatarUrl = group.AvatarUrl,
            Type = group.Type,
            Owner = MapToUserDto(group.Owner),
            MemberCount = memberCount,
            CreatedAt = group.CreatedAt,
            Members = group.Members.Take(50).Select(m => new GroupMemberDto
            {
                UserId = m.UserId,
                User = MapToUserDto(m.User),
                Role = m.Role,
                JoinedAt = m.JoinedAt,
                IsMuted = m.IsMuted
            }).ToList(),
            InviteCode = isMember && (membership?.Role >= MemberRole.Admin || group.AllowMemberInvites) 
                ? group.InviteCode 
                : null,
            AllowMemberInvites = group.AllowMemberInvites,
            UnreadCount = membership != null 
                ? await GetUnreadCountAsync(groupId, userId, membership.LastReadAt, cancellationToken)
                : 0
        };
    }

    public async Task<IReadOnlyList<GroupDto>> GetUserGroupsAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var groups = await _unitOfWork.Groups.GetUserGroupsAsync(userId, cancellationToken);
        var result = new List<GroupDto>();

        foreach (var group in groups)
        {
            var membership = await _unitOfWork.Groups.GetMembershipAsync(group.Id, userId, cancellationToken);
            var memberCount = await _unitOfWork.Groups.GetMemberCountAsync(group.Id, cancellationToken);
            
            // Get last message
            var messages = await _unitOfWork.Messages.GetGroupMessagesAsync(
                group.Id, 0, 1, null, cancellationToken);
            var lastMessage = messages.FirstOrDefault();

            result.Add(new GroupDto
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                AvatarUrl = group.AvatarUrl,
                Type = group.Type,
                Owner = MapToUserDto(group.Owner),
                MemberCount = memberCount,
                CreatedAt = group.CreatedAt,
                LastMessage = lastMessage != null 
                    ? MapToMessageDto(lastMessage) 
                    : null,
                UnreadCount = membership != null
                    ? await GetUnreadCountAsync(group.Id, userId, membership.LastReadAt, cancellationToken)
                    : 0
            });
        }

        return result;
    }

    public async Task<GroupDetailDto> UpdateGroupAsync(
        Guid groupId, 
        Guid userId, 
        UpdateGroupRequest request, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        var membership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (membership == null || membership.Role < MemberRole.Admin)
            throw new ForbiddenException("You don't have permission to update this group");

        if (request.Name != null)
            group.Name = request.Name;
        if (request.Description != null)
            group.Description = request.Description;
        if (request.AvatarUrl != null)
            group.AvatarUrl = request.AvatarUrl;
        if (request.AllowMemberInvites.HasValue)
            group.AllowMemberInvites = request.AllowMemberInvites.Value;

        group.UpdatedAt = DateTime.UtcNow;
        group.UpdatedBy = userId;

        await _unitOfWork.Groups.UpdateAsync(group, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetGroupAsync(groupId, userId, cancellationToken);
    }

    public async Task DeleteGroupAsync(
        Guid groupId, 
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        if (group.OwnerId != userId)
            throw new ForbiddenException("Only the owner can delete the group");

        group.IsDeleted = true;
        group.DeletedAt = DateTime.UtcNow;
        group.DeletedBy = userId;

        await _unitOfWork.Groups.UpdateAsync(group, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GroupDto>> SearchGroupsAsync(
        GroupSearchRequest request, 
        CancellationToken cancellationToken = default)
    {
        var groups = await _unitOfWork.Groups.SearchGroupsAsync(
            request.SearchTerm, request.Skip, request.Take, cancellationToken);

        var result = new List<GroupDto>();
        foreach (var group in groups)
        {
            var memberCount = await _unitOfWork.Groups.GetMemberCountAsync(group.Id, cancellationToken);
            var owner = await _unitOfWork.Users.GetByIdAsync(group.OwnerId, cancellationToken);
            result.Add(new GroupDto
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                AvatarUrl = group.AvatarUrl,
                Type = group.Type,
                Owner = MapToUserDto(owner!),
                MemberCount = memberCount,
                CreatedAt = group.CreatedAt
            });
        }

        return result;
    }

    public async Task<GroupMemberDto> JoinGroupAsync(
        Guid groupId, 
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        if (group.Type != GroupType.Public)
            throw new ForbiddenException("This group requires an invitation");

        var existingMember = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (existingMember != null)
            throw new ValidationException("You are already a member of this group");

        var memberCount = await _unitOfWork.Groups.GetMemberCountAsync(groupId, cancellationToken);
        if (memberCount >= group.MaxMembers)
            throw new ValidationException("Group has reached maximum capacity");

        var member = new GroupMember
        {
            GroupId = groupId,
            UserId = userId,
            Role = MemberRole.Member,
            JoinedAt = DateTime.UtcNow
        };

        await _unitOfWork.Groups.AddMemberAsync(member, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        return new GroupMemberDto
        {
            UserId = userId,
            User = MapToUserDto(user!),
            Role = member.Role,
            JoinedAt = member.JoinedAt,
            IsMuted = false
        };
    }

    public async Task<GroupMemberDto> JoinGroupByCodeAsync(
        Guid userId, 
        JoinGroupByCodeRequest request, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByInviteCodeAsync(request.InviteCode, cancellationToken);
        if (group == null)
            throw new NotFoundException("Invalid or expired invite code");

        var existingMember = await _unitOfWork.Groups.GetMembershipAsync(group.Id, userId, cancellationToken);
        if (existingMember != null)
            throw new ValidationException("You are already a member of this group");

        var memberCount = await _unitOfWork.Groups.GetMemberCountAsync(group.Id, cancellationToken);
        if (memberCount >= group.MaxMembers)
            throw new ValidationException("Group has reached maximum capacity");

        var member = new GroupMember
        {
            GroupId = group.Id,
            UserId = userId,
            Role = MemberRole.Member,
            JoinedAt = DateTime.UtcNow
        };

        await _unitOfWork.Groups.AddMemberAsync(member, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        return new GroupMemberDto
        {
            UserId = userId,
            User = MapToUserDto(user!),
            Role = member.Role,
            JoinedAt = member.JoinedAt,
            IsMuted = false
        };
    }

    public async Task LeaveGroupAsync(
        Guid groupId, 
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        var membership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (membership == null)
            throw new ValidationException("You are not a member of this group");

        if (group.OwnerId == userId)
        {
            // Transfer ownership to another admin or delete the group
            var admins = await _unitOfWork.Groups.GetMembersAsync(groupId, 0, 100, cancellationToken);
            var newOwner = admins
                .Where(m => m.UserId != userId && m.Role >= MemberRole.Admin)
                .OrderByDescending(m => m.Role)
                .FirstOrDefault();

            if (newOwner != null)
            {
                group.OwnerId = newOwner.UserId;
                await _unitOfWork.Groups.UpdateMemberRoleAsync(groupId, newOwner.UserId, MemberRole.Owner, cancellationToken);
                await _unitOfWork.Groups.UpdateAsync(group, cancellationToken);
            }
            else
            {
                // Delete the group if no other admins
                group.IsDeleted = true;
                group.DeletedAt = DateTime.UtcNow;
                await _unitOfWork.Groups.UpdateAsync(group, cancellationToken);
            }
        }

        await _unitOfWork.Groups.RemoveMemberAsync(groupId, userId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GroupMemberDto>> InviteMembersAsync(
        Guid groupId, 
        Guid userId, 
        InviteMembersRequest request, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        var membership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (membership == null)
            throw new ForbiddenException("You are not a member of this group");

        if (!group.AllowMemberInvites && membership.Role < MemberRole.Admin)
            throw new ForbiddenException("You don't have permission to invite members");

        var memberCount = await _unitOfWork.Groups.GetMemberCountAsync(groupId, cancellationToken);
        var availableSlots = group.MaxMembers - memberCount;

        if (request.UserIds.Count > availableSlots)
            throw new ValidationException($"Cannot invite {request.UserIds.Count} members. Only {availableSlots} slots available.");

        var newMembers = new List<GroupMemberDto>();

        foreach (var inviteeId in request.UserIds)
        {
            // Check if already a member
            var existingMember = await _unitOfWork.Groups.GetMembershipAsync(groupId, inviteeId, cancellationToken);
            if (existingMember != null)
                continue;

            // Check if user exists
            var invitee = await _unitOfWork.Users.GetByIdAsync(inviteeId, cancellationToken);
            if (invitee == null)
                continue;

            // Check if blocked
            if (await _unitOfWork.Users.IsBlockedAsync(inviteeId, userId, cancellationToken))
                continue;

            var member = new GroupMember
            {
                GroupId = groupId,
                UserId = inviteeId,
                Role = MemberRole.Member,
                JoinedAt = DateTime.UtcNow,
                InvitedBy = userId
            };

            await _unitOfWork.Groups.AddMemberAsync(member, cancellationToken);
            
            newMembers.Add(new GroupMemberDto
            {
                UserId = inviteeId,
                User = MapToUserDto(invitee),
                Role = member.Role,
                JoinedAt = member.JoinedAt,
                IsMuted = false
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return newMembers;
    }

    public async Task RemoveMemberAsync(
        Guid groupId, 
        Guid userId, 
        Guid targetUserId, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        var userMembership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (userMembership == null || userMembership.Role < MemberRole.Moderator)
            throw new ForbiddenException("You don't have permission to remove members");

        var targetMembership = await _unitOfWork.Groups.GetMembershipAsync(groupId, targetUserId, cancellationToken);
        if (targetMembership == null)
            throw new NotFoundException("Member not found");

        if (targetMembership.Role >= userMembership.Role)
            throw new ForbiddenException("You cannot remove a member with equal or higher role");

        if (targetUserId == group.OwnerId)
            throw new ForbiddenException("Cannot remove the group owner");

        await _unitOfWork.Groups.RemoveMemberAsync(groupId, targetUserId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<GroupMemberDto> UpdateMemberRoleAsync(
        Guid groupId, 
        Guid userId, 
        Guid targetUserId, 
        UpdateMemberRoleRequest request, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        var userMembership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (userMembership == null || userMembership.Role < MemberRole.Admin)
            throw new ForbiddenException("You don't have permission to change roles");

        var targetMembership = await _unitOfWork.Groups.GetMembershipAsync(groupId, targetUserId, cancellationToken);
        if (targetMembership == null)
            throw new NotFoundException("Member not found");

        if (request.Role == MemberRole.Owner)
            throw new ForbiddenException("Cannot assign owner role directly");

        if (targetMembership.Role >= userMembership.Role && userId != group.OwnerId)
            throw new ForbiddenException("You cannot change role of a member with equal or higher role");

        if (request.Role >= userMembership.Role && userId != group.OwnerId)
            throw new ForbiddenException("You cannot assign a role equal or higher than your own");

        await _unitOfWork.Groups.UpdateMemberRoleAsync(groupId, targetUserId, request.Role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var user = await _unitOfWork.Users.GetByIdAsync(targetUserId, cancellationToken);
        return new GroupMemberDto
        {
            UserId = targetUserId,
            User = MapToUserDto(user!),
            Role = request.Role,
            JoinedAt = targetMembership.JoinedAt,
            IsMuted = targetMembership.IsMuted
        };
    }

    public async Task<IReadOnlyList<GroupMemberDto>> GetMembersAsync(
        Guid groupId, 
        Guid userId, 
        int skip = 0, 
        int take = 50, 
        CancellationToken cancellationToken = default)
    {
        if (!await _unitOfWork.Groups.IsMemberAsync(groupId, userId, cancellationToken))
            throw new ForbiddenException("You are not a member of this group");

        var members = await _unitOfWork.Groups.GetMembersAsync(groupId, skip, take, cancellationToken);
        
        return members.Select(m => new GroupMemberDto
        {
            UserId = m.UserId,
            User = MapToUserDto(m.User),
            Role = m.Role,
            JoinedAt = m.JoinedAt,
            IsMuted = m.IsMuted
        }).ToList();
    }

    public async Task<string> GenerateInviteCodeAsync(
        Guid groupId, 
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        var membership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (membership == null || membership.Role < MemberRole.Admin)
            throw new ForbiddenException("You don't have permission to generate invite codes");

        group.InviteCode = GenerateRandomCode(8);
        group.InviteCodeExpiresAt = DateTime.UtcNow.AddDays(7);
        group.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Groups.UpdateAsync(group, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return group.InviteCode;
    }

    public async Task RevokeInviteCodeAsync(
        Guid groupId, 
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        var group = await _unitOfWork.Groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
            throw new NotFoundException("Group not found");

        var membership = await _unitOfWork.Groups.GetMembershipAsync(groupId, userId, cancellationToken);
        if (membership == null || membership.Role < MemberRole.Admin)
            throw new ForbiddenException("You don't have permission to revoke invite codes");

        group.InviteCode = null;
        group.InviteCodeExpiresAt = null;
        group.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Groups.UpdateAsync(group, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<int> GetUnreadCountAsync(
        Guid groupId, 
        Guid userId, 
        DateTime? lastReadAt, 
        CancellationToken cancellationToken)
    {
        if (!lastReadAt.HasValue)
            return 0;

        return await _unitOfWork.Messages.GetUnreadCountAsync(
            groupId, userId, lastReadAt.Value, cancellationToken);
    }

    private static string GenerateRandomCode(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        return new string(Enumerable.Repeat(chars, length)
            .Select(s => s[random.Next(s.Length)]).ToArray());
    }

    private static UserDto MapToUserDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Status = user.Status,
            LastSeenAt = user.LastSeenAt
        };
    }

    private static MessageDto MapToMessageDto(Message message)
    {
        return new MessageDto
        {
            Id = message.Id,
            GroupId = message.GroupId,
            Sender = MapToUserDto(message.Sender),
            Content = message.Content,
            Type = message.Type,
            IsEdited = message.IsEdited,
            EditedAt = message.EditedAt,
            IsPinned = message.IsPinned,
            CreatedAt = message.CreatedAt
        };
    }
}
