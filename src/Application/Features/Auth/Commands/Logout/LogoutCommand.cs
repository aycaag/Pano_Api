namespace Application.Features.Auth.Commands.Logout;

/// <summary>Bu cihazın oturumunu (refresh token ailesini) kapatır. Token bilinmiyorsa da başarılı döner (idempotent).</summary>
public sealed record LogoutCommand(string RefreshToken) : IRequest<Result>;
