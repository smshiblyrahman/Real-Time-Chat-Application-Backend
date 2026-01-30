using RealTimeChat.Application.DTOs;

namespace RealTimeChat.Application.Services;

public interface IUserService
{
    Task<UserProfileDto> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserDto> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<UserSearchResult> SearchUsersAsync(string searchTerm, int skip = 0, int take = 20, CancellationToken cancellationToken = default);
    Task BlockUserAsync(Guid userId, Guid targetUserId, CancellationToken cancellationToken = default);
    Task UnblockUserAsync(Guid userId, Guid targetUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserDto>> GetBlockedUsersAsync(Guid userId, CancellationToken cancellationToken = default);
}
