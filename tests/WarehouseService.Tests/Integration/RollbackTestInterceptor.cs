using Microsoft.EntityFrameworkCore.Diagnostics;

namespace WarehouseService.Tests.Integration;

public class RollbackTestInterceptor : SaveChangesInterceptor
{
    public bool FailureTriggered { get; private set; }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        // Simulate a failure after database changes have been saved
        // but before the surrounding transaction is committed.
        FailureTriggered = true;

        throw new InvalidOperationException("Simulated failure before transaction commit.");
    }
}