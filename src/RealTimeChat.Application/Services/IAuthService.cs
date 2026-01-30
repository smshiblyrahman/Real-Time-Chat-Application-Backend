using RealTimeChat.Application.DTOs;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    string GenerateAccessToken(User user);
    (string token, DateTime expires) GenerateRefreshToken();
    Guid? ValidateToken(string token);
}
