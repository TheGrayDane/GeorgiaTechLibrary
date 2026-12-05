using Microsoft.EntityFrameworkCore;

namespace NotificationService.Tests;

public sealed class NotificationDatabaseFixture : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await using var dbContext =
            TestDatabase.CreateContext();

        await dbContext.Database.MigrateAsync();

        if (!await dbContext.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Unable to connect to NotificationTestDb.");
        }

        var pendingMigrations =
            await dbContext.Database.GetPendingMigrationsAsync();

        if (pendingMigrations.Any())
        {
            throw new InvalidOperationException(
                "NotificationTestDb has pending migrations.");
        }
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }
}