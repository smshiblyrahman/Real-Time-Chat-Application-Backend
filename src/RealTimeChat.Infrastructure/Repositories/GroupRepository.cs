using Microsoft.EntityFrameworkCore;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces.Repositories;
using RealTimeChat.Infrastructure.Data;

namespace RealTimeChat.Infrastructure.Repositories;

public class GroupRepository : Repository<ChatGroup>, IGroupRepository
{
    public GroupRepository(ChatDbContext context) : base(context)
    {
    }

    public async Task<ChatGroup?> GetWithMembersAsync(
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(g => g.Members)
                .ThenInclude(m => m.User)
            .Include(g => g.Owner)
            .FirstOrDefaultAsync(g => g.Id == groupId, cancellationToken);
    }

    public async Task<IReadOnlyList<ChatGroup>> GetUserGroupsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(g => g.Owner)
            .Where(g => g.Members.Any(m => m.UserId == userId))
            .OrderByDescending(g => g.Messages
                .Where(m => !m.IsDeleted)
                .Max(m => (DateTime?)m.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChatGroup>> SearchGroupsAsync(
        string searchTerm,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(g => g.Type == GroupType.Public &&
                       (EF.Functions.ILike(g.Name, $"%{searchTerm}%") ||
                        (g.Description != null && EF.Functions.ILike(g.Description, $"%{searchTerm}%"))))
            .OrderBy(g => g.Name)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<ChatGroup?> GetByInviteCodeAsync(
        string inviteCode,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(g => g.InviteCode == inviteCode &&
                                     (g.InviteCodeExpiresAt == null || g.InviteCodeExpiresAt > DateTime.UtcNow),
                cancellationToken);
    }

    public async Task<bool> IsMemberAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.GroupMembers
            .AnyAsync(gm => gm.GroupId == groupId && gm.UserId == userId, cancellationToken);
    }

    public async Task<GroupMember?> GetMembershipAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.GroupMembers
            .Include(gm => gm.User)
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<GroupMember>> GetMembersAsync(
        Guid groupId,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        return await _context.GroupMembers
            .Include(gm => gm.User)
            .Where(gm => gm.GroupId == groupId)
            .OrderBy(gm => gm.Role)
            .ThenBy(gm => gm.JoinedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task AddMemberAsync(
        GroupMember member,
        CancellationToken cancellationToken = default)
    {
        await _context.GroupMembers.AddAsync(member, cancellationToken);
    }

    public async Task RemoveMemberAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await _context.GroupMembers
            .Where(gm => gm.GroupId == groupId && gm.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task UpdateMemberRoleAsync(
        Guid groupId,
        Guid userId,
        MemberRole role,
        CancellationToken cancellationToken = default)
    {
        await _context.GroupMembers
            .Where(gm => gm.GroupId == groupId && gm.UserId == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(gm => gm.Role, role)
                .SetProperty(gm => gm.UpdatedAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async Task<int> GetMemberCountAsync(
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        return await _context.GroupMembers
            .CountAsync(gm => gm.GroupId == groupId, cancellationToken);
    }
}
