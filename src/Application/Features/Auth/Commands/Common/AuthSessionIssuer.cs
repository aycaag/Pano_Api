namespace Application.Features.Auth.Commands.Common;

/// <summary>Login ve refresh akışlarının ortak adımı: access token + refresh token üretip refresh token kaydını ekler.</summary>
internal static class AuthSessionIssuer
{
    public static async Task<(AuthTokensResponse Response, RefreshToken Entity)> IssueAsync(
        AuthenticatedUser user,
        Guid familyId,
        ITokenService tokenService,
        IRefreshTokenRepository refreshTokenRepository,
        DateTimeOffset now,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var accessToken = tokenService.CreateAccessToken(user.Principal, now);
        var refreshToken = tokenService.CreateRefreshToken(now);

        var entity = RefreshToken.Issue(
            user.UserId,
            refreshToken.Hash,
            familyId,
            user.SecurityStamp,
            now,
            refreshToken.ExpiresAt,
            ipAddress);

        await refreshTokenRepository.AddAsync(entity, cancellationToken);

        var response = new AuthTokensResponse(
            accessToken.Token,
            accessToken.ExpiresAt,
            refreshToken.Token,
            refreshToken.ExpiresAt);

        return (response, entity);
    }
}
