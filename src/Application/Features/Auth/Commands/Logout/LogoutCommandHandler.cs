namespace Application.Features.Auth.Commands.Logout;

public sealed class LogoutCommandHandler(
    ITokenService tokenService,
    IRefreshTokenRepository refreshTokenRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var token = await refreshTokenRepository.GetByHashAsync(hash, cancellationToken);
        if (token is null)
        {
            return Result.Success();
        }

        var now = dateTimeProvider.UtcNow;
        var family = await refreshTokenRepository.ListUnrevokedByFamilyAsync(token.FamilyId, cancellationToken);
        foreach (var member in family)
        {
            member.Revoke(RefreshTokenRevokeReason.Logout, now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
