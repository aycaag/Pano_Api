namespace Application.Common.Models;

public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAt);

public sealed record IssuedRefreshToken(string Token, string Hash, DateTimeOffset ExpiresAt);

/// <summary>Kimliği doğrulanmış, oturum açmaya uygun kullanıcı.</summary>
public sealed record AuthenticatedUser(string UserId, ClaimsPrincipal Principal, string SecurityStamp);
