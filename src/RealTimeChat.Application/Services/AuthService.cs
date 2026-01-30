using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RealTimeChat.Application.DTOs;
using RealTimeChat.Application.Exceptions;
using RealTimeChat.Application.Settings;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces;

namespace RealTimeChat.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly JwtSettings _jwtSettings;

    public AuthService(IUnitOfWork unitOfWork, IOptions<JwtSettings> jwtSettings)
    {
        _unitOfWork = unitOfWork;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request, 
        CancellationToken cancellationToken = default)
    {
        // Check if username exists
        var existingUser = await _unitOfWork.Users.GetByUsernameAsync(request.Username, cancellationToken);
        if (existingUser != null)
            throw new ValidationException("Username is already taken");

        // Check if email exists
        existingUser = await _unitOfWork.Users.GetByEmailAsync(request.Email, cancellationToken);
        if (existingUser != null)
            throw new ValidationException("Email is already registered");

        // Create user
        var user = new User
        {
            Username = request.Username,
            Email = request.Email.ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            DisplayName = request.DisplayName ?? request.Username,
            Status = UserStatus.Offline
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        
        // Create refresh token
        var (refreshTokenValue, refreshTokenExpires) = GenerateRefreshToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAt = refreshTokenExpires
        };
        
        await _unitOfWork.Repository<RefreshToken>().AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Generate access token
        var accessToken = GenerateAccessToken(user);
        var accessTokenExpires = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);

        return new AuthResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            DisplayName = user.DisplayName,
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            AccessTokenExpires = accessTokenExpires,
            RefreshTokenExpires = refreshTokenExpires
        };
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request, 
        CancellationToken cancellationToken = default)
    {
        // Find user by username or email
        var user = await _unitOfWork.Users.GetByUsernameAsync(request.UsernameOrEmail, cancellationToken)
                   ?? await _unitOfWork.Users.GetByEmailAsync(request.UsernameOrEmail, cancellationToken);

        if (user == null)
            throw new UnauthorizedException("Invalid credentials");

        // Verify password
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid credentials");

        // Create refresh token
        var (refreshTokenValue, refreshTokenExpires) = GenerateRefreshToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAt = refreshTokenExpires
        };
        
        await _unitOfWork.Repository<RefreshToken>().AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Generate access token
        var accessToken = GenerateAccessToken(user);
        var accessTokenExpires = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);

        return new AuthResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            DisplayName = user.DisplayName,
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            AccessTokenExpires = accessTokenExpires,
            RefreshTokenExpires = refreshTokenExpires
        };
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        string refreshToken, 
        CancellationToken cancellationToken = default)
    {
        var token = await _unitOfWork.Repository<RefreshToken>()
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken, cancellationToken);

        if (token == null || !token.IsActive)
            throw new UnauthorizedException("Invalid or expired refresh token");

        var user = await _unitOfWork.Users.GetByIdAsync(token.UserId, cancellationToken);
        if (user == null)
            throw new UnauthorizedException("User not found");

        // Revoke old token
        token.RevokedAt = DateTime.UtcNow;
        token.ReasonRevoked = "Replaced by new token";
        await _unitOfWork.Repository<RefreshToken>().UpdateAsync(token, cancellationToken);

        // Create new refresh token
        var (newRefreshTokenValue, newRefreshTokenExpires) = GenerateRefreshToken();
        token.ReplacedByToken = newRefreshTokenValue;
        
        var newRefreshToken = new RefreshToken
        {
            UserId = user.Id,
            Token = newRefreshTokenValue,
            ExpiresAt = newRefreshTokenExpires
        };
        
        await _unitOfWork.Repository<RefreshToken>().AddAsync(newRefreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Generate new access token
        var accessToken = GenerateAccessToken(user);
        var accessTokenExpires = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);

        return new AuthResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            DisplayName = user.DisplayName,
            AccessToken = accessToken,
            RefreshToken = newRefreshTokenValue,
            AccessTokenExpires = accessTokenExpires,
            RefreshTokenExpires = newRefreshTokenExpires
        };
    }

    public async Task RevokeTokenAsync(
        string refreshToken, 
        CancellationToken cancellationToken = default)
    {
        var token = await _unitOfWork.Repository<RefreshToken>()
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken, cancellationToken);

        if (token == null)
            throw new NotFoundException("Token not found");

        if (!token.IsActive)
            return;

        token.RevokedAt = DateTime.UtcNow;
        token.ReasonRevoked = "Revoked by user";
        await _unitOfWork.Repository<RefreshToken>().UpdateAsync(token, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ChangePasswordAsync(
        Guid userId, 
        ChangePasswordRequest request, 
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            throw new NotFoundException("User not found");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new ValidationException("Current password is incorrect");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        
        await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public string GenerateAccessToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("displayName", user.DisplayName ?? user.Username)
        };

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public (string token, DateTime expires) GenerateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        
        var token = Convert.ToBase64String(randomNumber);
        var expires = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        
        return (token, expires);
    }

    public Guid? ValidateToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return null;

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_jwtSettings.SecretKey);

        try
        {
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out var validatedToken);

            var jwtToken = (JwtSecurityToken)validatedToken;
            var userId = Guid.Parse(jwtToken.Claims.First(x => x.Type == "sub").Value);

            return userId;
        }
        catch
        {
            return null;
        }
    }
}
