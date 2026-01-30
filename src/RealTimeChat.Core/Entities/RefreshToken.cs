using System.ComponentModel.DataAnnotations;

namespace RealTimeChat.Core.Entities;

/// <summary>
/// Represents a refresh token for JWT authentication
/// </summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    
    [Required]
    [MaxLength(500)]
    public string Token { get; set; } = string.Empty;
    
    public DateTime ExpiresAt { get; set; }
    
    public DateTime? RevokedAt { get; set; }
    
    [MaxLength(50)]
    public string? RevokedByIp { get; set; }
    
    [MaxLength(500)]
    public string? ReplacedByToken { get; set; }
    
    [MaxLength(100)]
    public string? ReasonRevoked { get; set; }
    
    [MaxLength(50)]
    public string? CreatedByIp { get; set; }
    
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    
    public bool IsRevoked => RevokedAt != null;
    
    public bool IsActive => !IsRevoked && !IsExpired;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
}
