using System.Security.Cryptography;
using System.Text;
using Infrastructure.Services.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Services;

public sealed class TokenService(IOptions<JwtSettings> jwtOptions, IOptions<IdentityOptions> identityOptions) : ITokenService
{
    private const int RefreshTokenBytes = 64;

    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtSettings _settings = jwtOptions.Value;
    private readonly string _securityStampClaimType = identityOptions.Value.ClaimsIdentity.SecurityStampClaimType;

    public TimeSpan RefreshTokenReuseGrace => TimeSpan.FromSeconds(_settings.RefreshTokenReuseGraceSeconds);

    public IssuedAccessToken CreateAccessToken(ClaimsPrincipal principal, DateTimeOffset now)
    {
        var expiresAt = now.AddMinutes(_settings.AccessTokenMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Claims = BuildClaims(principal),
            SigningCredentials = new SigningCredentials(CreateSigningKey(_settings.SigningKey), SecurityAlgorithms.HmacSha256)
        };

        return new IssuedAccessToken(Handler.CreateToken(descriptor), expiresAt);
    }

    public IssuedRefreshToken CreateRefreshToken(DateTimeOffset now)
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        return new IssuedRefreshToken(token, HashRefreshToken(token), now.AddDays(_settings.RefreshTokenDays));
    }

    public string HashRefreshToken(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

    public static SymmetricSecurityKey CreateSigningKey(string signingKey) =>
        new(Encoding.UTF8.GetBytes(signingKey));

    /// <summary>
    ///     Identity principal'ındaki claim'leri kısa JWT adlarına çevirir. JwtBearer gelen token'da bunları
    ///     tekrar ClaimTypes.* karşılıklarına eşler (MapInboundClaims), böylece ICurrentUserService değişmeden çalışır.
    ///     Security stamp token'a yazılmaz.
    /// </summary>
    private Dictionary<string, object> BuildClaims(ClaimsPrincipal principal)
    {
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N")
        };

        var roles = new List<string>();

        foreach (var claim in principal.Claims)
        {
            if (claim.Type == _securityStampClaimType) continue;

            switch (claim.Type)
            {
                case ClaimTypes.NameIdentifier:
                    claims[JwtRegisteredClaimNames.Sub] = claim.Value;
                    break;
                case ClaimTypes.Name:
                    claims[JwtRegisteredClaimNames.UniqueName] = claim.Value;
                    break;
                case ClaimTypes.Email:
                    claims[JwtRegisteredClaimNames.Email] = claim.Value;
                    break;
                case ClaimTypes.Role:
                    roles.Add(claim.Value);
                    break;
                case "fullName":
                case "departmentId":
                    claims[claim.Type] = claim.Value;
                    break;
            }
        }

        if (roles.Count > 0)
        {
            claims["role"] = roles.Count == 1 ? roles[0] : roles.ToArray();
        }

        return claims;
    }
}
