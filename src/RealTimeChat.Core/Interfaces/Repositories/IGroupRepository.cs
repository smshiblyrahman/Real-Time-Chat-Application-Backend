using RealTimeChat.Core.Entities;

namespace RealTimeChat.Core.Interfaces.Repositories;

public interface IGroupRepository : IRepository<ChatGroup>
{
    Task<ChatGroup?> GetWithMembersAsync(
        Guid groupId, 
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<ChatGroup>> GetUserGroupsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<ChatGroup>> SearchGroupsAsync(
        string searchTerm,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default);
    
    Task<ChatGroup?> GetByInviteCodeAsync(
        string inviteCode,
        CancellationToken cancellationToken = default);
    
    Task<bool> IsMemberAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<GroupMember?> GetMembershipAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<GroupMember>> GetMembersAsync(
        Guid groupId,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default);
    
    Task AddMemberAsync(
        GroupMember member,
        CancellationToken cancellationToken = default);
    
    Task RemoveMemberAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken = default);
    
    Task UpdateMemberRoleAsync(
        Guid groupId,
        Guid userId,
        MemberRole role,
        CancellationToken cancellationToken = default);
    
    Task<int> GetMemberCountAsync(
        Guid groupId,
        CancellationToken cancellationToken = default);
}
