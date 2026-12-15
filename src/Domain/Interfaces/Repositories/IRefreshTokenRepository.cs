namespace Domain.Interfaces.Repositories;

public interface IRefreshTokenRepository : IRepository<RefreshToken, Guid>
{
    /// <summary>Hash ile token'ı izlenen (tracked) olarak getirir.</summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Aynı ailedeki (cihaz oturumu) iptal edilmemiş token'ları izlenen olarak getirir.</summary>
    Task<List<RefreshToken>> ListUnrevokedByFamilyAsync(Guid familyId, CancellationToken cancellationToken);
}
