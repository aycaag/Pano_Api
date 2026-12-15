namespace Domain.Common;

/// <summary>
///     Bu arayüzü uygulayan entity'lerin değişiklikleri <c>AuditLogInterceptor</c> tarafından
///     <c>dbo.AuditLog</c>'a yazılmaz. Gizli değer (token hash'i vb.) taşıyan veya çok sık değişen tablolar için.
/// </summary>
public interface IAuditExcluded;
