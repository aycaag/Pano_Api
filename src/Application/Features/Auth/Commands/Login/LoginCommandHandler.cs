namespace Application.Features.Auth.Commands.Login;

public sealed class LoginCommandHandler(
    IIdentityService identityService,
    ITokenService tokenService,
    IRefreshTokenRepository refreshTokenRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUserService)
    : IRequestHandler<LoginCommand, Result<AuthTokensResponse>>
{
    public async Task<Result<AuthTokensResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var authResult = await identityService.AuthenticateAsync(request.Email, request.Password);
        if (authResult.IsFailure)
        {
            return Result.Failure<AuthTokensResponse>(authResult.Error);
        }

        // Her login yeni bir cihaz oturumu (refresh token ailesi) başlatır.
        var (response, _) = await AuthSessionIssuer.IssueAsync(
            authResult.Value,
            Guid.CreateVersion7(),
            tokenService,
            refreshTokenRepository,
            dateTimeProvider.UtcNow,
            currentUserService.IpAddress,
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(response);
    }
}
