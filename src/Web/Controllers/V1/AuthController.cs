namespace Web.Controllers.V1;

/// <summary>
///     E-posta/şifre ile oturum yönetimi. Her istemci API'ye "Authorization: Bearer &lt;access token&gt;" ile gelir.
///     Refresh token taşıması istemciye göre değişir:
///     - Web: login'de <c>useCookie: true</c> → refresh token HttpOnly cookie'de döner, gövdede dönmez.
///       Refresh/logout gövdesiz çağrılır, cookie tarayıcı tarafından eklenir.
///     - Mobil: refresh token gövdede döner; refresh/logout'ta gövdede <c>refreshToken</c> gönderilir.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")] // RefreshTokenCookie.Path ile aynı olmalı (cookie path'i case-sensitive)
public class AuthController : BaseApiController
{
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthTokensResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(WebAuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new LoginCommand(request.Email, request.Password), cancellationToken);
        return result.Match(tokens => TokenResult(tokens, request.UseCookie), CustomResults.Problem);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthTokensResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(WebAuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IResult> Refresh(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshRequest? request,
        CancellationToken cancellationToken)
    {
        // Gövdede token varsa mobil, yoksa web (cookie).
        var useCookie = string.IsNullOrWhiteSpace(request?.RefreshToken);
        var refreshToken = useCookie ? RefreshTokenCookie.Read(Request) : request!.RefreshToken;

        if (refreshToken is null)
        {
            return CustomResults.Problem(Result.Failure(
                Error.Unauthorized(ErrorCodes.InvalidRefreshToken, "Refresh token gönderilmedi.")));
        }

        var result = await Mediator.Send(new RefreshTokenCommand(refreshToken), cancellationToken);

        if (result.IsFailure && useCookie)
        {
            RefreshTokenCookie.Delete(Response);
        }

        return result.Match(tokens => TokenResult(tokens, useCookie), CustomResults.Problem);
    }

    [AllowAnonymous] // access token süresi dolmuş olsa da çıkış yapılabilmeli
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IResult> Logout(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshRequest? request,
        CancellationToken cancellationToken)
    {
        var refreshToken = string.IsNullOrWhiteSpace(request?.RefreshToken)
            ? RefreshTokenCookie.Read(Request)
            : request.RefreshToken;

        RefreshTokenCookie.Delete(Response);

        if (refreshToken is null)
        {
            return Results.NoContent();
        }

        var result = await Mediator.Send(new LogoutCommand(refreshToken), cancellationToken);
        return result.Match(Results.NoContent, CustomResults.Problem);
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    public async Task<IResult> Me(CancellationToken cancellationToken)
    {
        var response = await Mediator.Send(new FindMeQuery(User), cancellationToken);
        return response.Match(Results.Ok, CustomResults.Problem);
    }

    private IResult TokenResult(AuthTokensResponse tokens, bool useCookie)
    {
        Response.Headers.CacheControl = "no-store";

        if (!useCookie)
        {
            return Results.Ok(tokens);
        }

        RefreshTokenCookie.Write(Response, tokens.RefreshToken, tokens.RefreshTokenExpiresAt);
        return Results.Ok(new WebAuthResponse(tokens.AccessToken, tokens.AccessTokenExpiresAt));
    }

    public sealed record LoginRequest(string Email, string Password, bool UseCookie = false);

    public sealed record RefreshRequest(string? RefreshToken);

    public sealed record WebAuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt);
}
