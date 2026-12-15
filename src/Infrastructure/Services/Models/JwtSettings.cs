namespace Infrastructure.Services.Models;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public const int MinSigningKeyBytes = 32; // HS256 için en az 256 bit

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    /// <summary>HS256 imza anahtarı. Production'da ortam değişkeni / secret store ile verilir (Jwt__SigningKey).</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
    public int RefreshTokenReuseGraceSeconds { get; set; } = 30;
}
