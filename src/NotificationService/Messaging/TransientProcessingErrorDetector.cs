using Npgsql;

namespace NotificationService.Messaging;

public static class TransientProcessingErrorDetector
{
    public static bool IsTransient(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            switch (current)
            {
                case OperationCanceledException:
                    return false;

                case NpgsqlException databaseException:
                    return databaseException.IsTransient;

                case TimeoutException:
                    return true;
            }
        }

        return false;
    }
}