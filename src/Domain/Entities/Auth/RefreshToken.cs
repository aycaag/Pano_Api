namespace Domain.Entities.Auth;

/// <summary>
///     Kullanıcının bir cihazdaki oturumunu temsil eden refresh token kaydı.
///     Token'ın kendisi saklanmaz; yalnızca SHA-256 hash'i tutulur.
///     Aynı login'den doğan token'lar aynı <see cref="FamilyId" />'yi paylaşır (rotation zinciri = cihaz oturumu).
/// </summary>
public class RefreshToken : BaseEntity<Guid>, IAuditExcluded
{
    public string UserId { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public Guid FamilyId { get; private set; }

    /// <summary>Token üretildiği andaki kullanıcı security stamp'i. Şifre değişince stamp değişir ve token geçersizleşir.</summary>
    public string SecurityStamp { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public string? CreatedByIp { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }
    public RefreshTokenRevokeReason? RevokedReason { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    private RefreshToken()
    {
    }

    public static RefreshToken Issue(
        string userId,
        string tokenHash,
        Guid familyId,
        string securityStamp,
        DateTimeOffset now,
        DateTimeOffset expiresAt,
        string? createdByIp)
    {
        return new RefreshToken
        {
            Id = Guid.CreateVersion7(now),
            UserId = userId,
            TokenHash = tokenHash,
            FamilyId = familyId,
            SecurityStamp = securityStamp,
            CreatedAt = now,
            ExpiresAt = expiresAt,
            CreatedByIp = createdByIp
        };
    }

    public bool IsRevoked => RevokedAt.HasValue;

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public bool IsActive(DateTimeOffset now) => !IsRevoked && !IsExpired(now);

    /// <summary>
    ///     Token yenilendikten kısa süre sonra (çoklu sekme / ağ tekrarı) tekrar kullanılmışsa true.
    ///     Bu durum çalınma (reuse) sayılmaz.
    /// </summary>
    public bool IsWithinRotationGrace(DateTimeOffset now, TimeSpan grace) =>
        RevokedReason == RefreshTokenRevokeReason.Rotated
        && RevokedAt.HasValue
        && now - RevokedAt.Value <= grace;

    public void MarkRotated(Guid replacedByTokenId, DateTimeOffset now)
    {
        if (IsRevoked) return;

        RevokedAt = now;
        RevokedReason = RefreshTokenRevokeReason.Rotated;
        ReplacedByTokenId = replacedByTokenId;
    }

    public void Revoke(RefreshTokenRevokeReason reason, DateTimeOffset now)
    {
        if (IsRevoked) return;

        RevokedAt = now;
        RevokedReason = reason;
    }
}
