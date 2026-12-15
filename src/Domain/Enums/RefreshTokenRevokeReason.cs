namespace Domain.Enums;

public enum RefreshTokenRevokeReason
{
    Rotated = 1,
    Logout = 2,
    ReuseDetected = 3,
    SessionInvalidated = 4
}
