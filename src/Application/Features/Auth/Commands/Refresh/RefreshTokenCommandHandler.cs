namespace Application.Features.Auth.Commands.Refresh;

/// <summary>
///     Refresh token rotasyonu:
///     - Geçerli token → yeni access + refresh token çifti, eski token "Rotated" olarak işaretlenir.
///     - Kısa süre önce yenilenmiş token (grace) → reuse sayılmaz, aynı aileden yeni çift verilir (çoklu sekme).
///     - Daha önce yenilenmiş/iptal edilmiş token tekrar gelirse → çalınma şüphesi, tüm aile (cihaz oturumu) iptal edilir.
///     - Kullanıcı silinmiş/kilitlenmiş ya da şifresi değişmişse (security stamp) → aile iptal edilir.
/// </summary>
public sealed class RefreshTokenCommandHandler(
    IIdentityService identityService,
    ITokenService tokenService,
    IRefreshTokenRepository refreshTokenRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUserService,
    ILogger<RefreshTokenCommandHandler> logger)
    : IRequestHandler<RefreshTokenCommand, Result<AuthTokensResponse>>
{
    public async Task<Result<AuthTokensResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        var hash = tokenService.HashRefreshToken(request.RefreshToken);

        var token = await refreshTokenRepository.GetByHashAsync(hash, cancellationToken);
        if (token is null)
        {
            return InvalidSession("Refresh token bulunamadı.");
        }

        if (token.IsRevoked && !token.IsWithinRotationGrace(now, tokenService.RefreshTokenReuseGrace))
        {
            if (token.RevokedReason == RefreshTokenRevokeReason.Rotated)
            {
                logger.LogWarning(
                    "Refresh token reuse detected. UserId={UserId} FamilyId={FamilyId} Ip={Ip}",
                    token.UserId, token.FamilyId, currentUserService.IpAddress);

                await RevokeFamilyAsync(token.FamilyId, RefreshTokenRevokeReason.ReuseDetected, now, cancellationToken);
            }

            return InvalidSession("Refresh token iptal edilmiş.");
        }

        if (token.IsExpired(now))
        {
            return InvalidSession("Refresh token süresi dolmuş.");
        }

        var sessionResult = await identityService.GetSessionUserAsync(token.UserId);
        if (sessionResult.IsFailure || sessionResult.Value.SecurityStamp != token.SecurityStamp)
        {
            await RevokeFamilyAsync(token.FamilyId, RefreshTokenRevokeReason.SessionInvalidated, now, cancellationToken);
            return InvalidSession("Kullanıcı oturumu artık geçerli değil.");
        }

        var (response, newToken) = await AuthSessionIssuer.IssueAsync(
            sessionResult.Value,
            token.FamilyId,
            tokenService,
            refreshTokenRepository,
            now,
            currentUserService.IpAddress,
            cancellationToken);

        token.MarkRotated(newToken.Id, now); // grace içindeki tekrar kullanımda token zaten revoked → no-op

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(response);
    }

    private async Task RevokeFamilyAsync(Guid familyId, RefreshTokenRevokeReason reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var family = await refreshTokenRepository.ListUnrevokedByFamilyAsync(familyId, cancellationToken);
        foreach (var member in family)
        {
            member.Revoke(reason, now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static Result<AuthTokensResponse> InvalidSession(string detail) =>
        Result.Failure<AuthTokensResponse>(Error.Unauthorized(ErrorCodes.InvalidRefreshToken, detail));
}
