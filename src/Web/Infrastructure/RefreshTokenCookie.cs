namespace Web.Infrastructure;

/// <summary>
///     Web istemcisinin refresh token'ı HttpOnly cookie'de taşınır; JavaScript okuyamaz.
///     Cookie yalnızca auth uç noktalarına gider (Path). Mobil istemci bu cookie'yi kullanmaz, token gövdede taşınır.
/// </summary>
public static class RefreshTokenCookie
{
    public const string Name = "PanoAPI_rt";

    /// <summary>Cookie path'i büyük/küçük harfe duyarlıdır; AuthController rotasıyla birebir aynı olmalı.</summary>
    public const string Path = "/api/v1/auth";

    public static void Write(HttpResponse response, string refreshToken, DateTimeOffset expiresAt) =>
        response.Cookies.Append(Name, refreshToken, CreateOptions(expiresAt));

    public static string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(Name, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, CreateOptions(expiresAt: null));

    private static CookieOptions CreateOptions(DateTimeOffset? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresAt,
        IsEssential = true
    };
}
