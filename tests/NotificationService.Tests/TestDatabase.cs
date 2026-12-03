
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NotificationService.Data;
using Npgsql;

namespace NotificationService.Tests;

internal static class TestDatabase
{
    private const string DatabaseName = "NotificationTestDb";

    public static NotificationDbContext CreateContext()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(TestDatabase).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString(DatabaseName)
            ?? throw new InvalidOperationException(
                "Test database connection string is missing.");

        var connectionBuilder =
            new NpgsqlConnectionStringBuilder(connectionString);

        // Prevent tests from targeting a non-test database.
        if (connectionBuilder.Database != DatabaseName)
        {
            throw new InvalidOperationException(
                "Integration tests must use NotificationTestDb.");
        }

        var options =
            new DbContextOptionsBuilder<NotificationDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        return new NotificationDbContext(options);
    }
}
