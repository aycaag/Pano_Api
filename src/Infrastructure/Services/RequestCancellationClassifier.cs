using Npgsql;

namespace Infrastructure.Services;

public class RequestCancellationClassifier : IRequestCancellationClassifier
{
    public bool IsCancelled(Exception exception, CancellationToken cancellationToken)
    {
        if (!cancellationToken.IsCancellationRequested)
            return false;

        // Npgsql iptal edilen sorgularda genelde OperationCanceledException fırlatır;
        // bağlantı/sorgu iptali NpgsqlException (ör. SqlState 57014 query_canceled) olarak da gelebilir.
        return exception is OperationCanceledException
            or TaskCanceledException
            or NpgsqlException;
    }
}
