using Testcontainers.PostgreSql;
using Microsoft.EntityFrameworkCore;
using WarehouseService.Data;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace WarehouseService.Tests.Integration;

public class WarehouseDatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container;
    private DbContextOptions<WarehouseDbContext> _dbContextOptions = null!;

    public WarehouseDatabaseFixture()
    {
        // Configure an isolated PostgreSQL container for integration tests.
        _container = new PostgreSqlBuilder("postgres:19.0")
            .WithDatabase("warehouse_test")
            .WithUsername("warehouse_test_user")
            .WithPassword("WarehouseTestPassword")
            .Build();
    }

    public WarehouseDbContext CreateDbContext(IInterceptor? interceptor = null)
    {
        // Use the standard configuration when no interceptor is required.
        if (interceptor == null)
        {
            return new WarehouseDbContext(_dbContextOptions);
        }

        // Add the interceptor only to the context used for fault injection.
        DbContextOptions<WarehouseDbContext> options = new DbContextOptionsBuilder<WarehouseDbContext>(_dbContextOptions)
            .AddInterceptors(interceptor)
            .Options;

        return new WarehouseDbContext(options);
    }

    public async Task InitializeAsync()
    {
        // Start the database before executing integration tests.
        await _container.StartAsync();

        // Configure EF Core using the isolated container connection.
        _dbContextOptions = new DbContextOptionsBuilder<WarehouseDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        // Apply the same database schema used by the Warehouse Service.
        await using WarehouseDbContext dbContext = CreateDbContext();

        await dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        // Remove the test container after all associated tests have completed.
        await _container.DisposeAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        // Create a separate context for database cleanup.
        await using WarehouseDbContext dbContext = CreateDbContext();

        // Delete dependent records first to respect foreign key constraints.
        await dbContext.StockReservationItems.ExecuteDeleteAsync();
        await dbContext.StockReservations.ExecuteDeleteAsync();
        await dbContext.InventoryItems.ExecuteDeleteAsync();
    }
}