namespace Application.Common.Interfaces;

/// <summary>
///     Access token (JWT) üretimi ve refresh token'ın kriptografik işlemleri.
///     Refresh token'ın saklanması/rotasyonu Application katmanındaki handler'ların işidir.
/// </summary>
public interface ITokenService
{
    IssuedAccessToken CreateAccessToken(ClaimsPrincipal principal, DateTimeOffset now);

    /// <summary>Kriptografik olarak rastgele yeni bir refresh token ve hash'ini üretir.</summary>
    IssuedRefreshToken CreateRefreshToken(DateTimeOffset now);

    string HashRefreshToken(string refreshToken);

    /// <summary>Yenilenmiş bir refresh token'ın reuse sayılmadan tekrar kabul edildiği süre (çoklu sekme / ağ tekrarı).</summary>
    TimeSpan RefreshTokenReuseGrace { get; }
}
