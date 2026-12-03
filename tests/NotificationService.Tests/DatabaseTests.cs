
using Microsoft.EntityFrameworkCore;

namespace NotificationService.Tests;

public sealed class DatabaseTests
{
    [Fact]
    public async Task TestDatabase_CanApplyMigrationsAndConnect()
    {
        await using var dbContext =
            TestDatabase.CreateContext();

        Assert.Equal(
            "NotificationTestDb",
            dbContext.Database.GetDbConnection().Database);

        await dbContext.Database.MigrateAsync();

        Assert.True(
            await dbContext.Database.CanConnectAsync());

        var pendingMigrations =
            await dbContext.Database.GetPendingMigrationsAsync();

        Assert.Empty(pendingMigrations);

        // Verify that both application tables can be queried.
        await dbContext.Notifications.CountAsync();
        await dbContext.ProcessedMessages.CountAsync();
    }
}
