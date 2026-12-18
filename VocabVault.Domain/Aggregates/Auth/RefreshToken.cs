using System.Security.Cryptography;
using System.Text;
using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Auth;

public class RefreshToken : BaseEntity<Guid>
{
    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    public string? CreatedByIp { get; private set; }

    public string? RevokedByIp { get; private set; }

    public string? UserAgent { get; private set; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    public bool IsRevoked => RevokedAt.HasValue;

    public bool IsActive => !IsRevoked && !IsExpired;

    private RefreshToken() { }

    public static (RefreshToken Entity, string PlainToken) Create(
           Guid userId,
           int expirationDays,
           string? ipAddress = null,
           string? userAgent = null)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);

        var plainToken = Convert.ToBase64String(randomBytes);

        var tokenHash = ComputeHash(plainToken);

        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(expirationDays),
            CreatedByIp = ipAddress,
            UserAgent = userAgent
        };

        return (entity, plainToken);
    }

    public void Revoke(string? ipAddress = null)
    {
        if (IsRevoked)
            return;

        RevokedAt = DateTime.UtcNow;
        RevokedByIp = ipAddress;
    }

    /// <summary>
    /// Thu hồi token này vì đã được đổi sang token mới (refresh token rotation).
    /// </summary>
    public void ReplaceWith(Guid newTokenId, string? ipAddress = null)
    {
        Revoke(ipAddress);
        ReplacedByTokenId = newTokenId;
    }

    public static string ComputeHash(string plainToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plainToken)));

    public bool VerifyToken(string plainToken)
    {
        return TokenHash == ComputeHash(plainToken);
    }
}
