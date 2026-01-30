using RealTimeChat.Application.DTOs;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Application.Services;

public interface IGroupService
{
    Task<GroupDetailDto> CreateGroupAsync(Guid userId, CreateGroupRequest request, CancellationToken cancellationToken = default);
    Task<GroupDetailDto> GetGroupAsync(Guid groupId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroupDto>> GetUserGroupsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<GroupDetailDto> UpdateGroupAsync(Guid groupId, Guid userId, UpdateGroupRequest request, CancellationToken cancellationToken = default);
    Task DeleteGroupAsync(Guid groupId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroupDto>> SearchGroupsAsync(GroupSearchRequest request, CancellationToken cancellationToken = default);
    Task<GroupMemberDto> JoinGroupAsync(Guid groupId, Guid userId, CancellationToken cancellationToken = default);
    Task<GroupMemberDto> JoinGroupByCodeAsync(Guid userId, JoinGroupByCodeRequest request, CancellationToken cancellationToken = default);
    Task LeaveGroupAsync(Guid groupId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroupMemberDto>> InviteMembersAsync(Guid groupId, Guid userId, InviteMembersRequest request, CancellationToken cancellationToken = default);
    Task RemoveMemberAsync(Guid groupId, Guid userId, Guid targetUserId, CancellationToken cancellationToken = default);
    Task<GroupMemberDto> UpdateMemberRoleAsync(Guid groupId, Guid userId, Guid targetUserId, UpdateMemberRoleRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroupMemberDto>> GetMembersAsync(Guid groupId, Guid userId, int skip = 0, int take = 50, CancellationToken cancellationToken = default);
    Task<string> GenerateInviteCodeAsync(Guid groupId, Guid userId, CancellationToken cancellationToken = default);
    Task RevokeInviteCodeAsync(Guid groupId, Guid userId, CancellationToken cancellationToken = default);
}
