using Microsoft.EntityFrameworkCore;
using WarehouseService.Models;

namespace WarehouseService.Data;

// Represents the database context for Warehouse Service.
// Inherits database functionality from Entity Framework Core.
public class WarehouseDbContext : DbContext
{
    // Receives database configuration through dependency injection
    // and passes it to the base DbContext class.
    public WarehouseDbContext(
        DbContextOptions<WarehouseDbContext> options)
        : base(options)
    {
    }

    // Provides access to inventory items in the database.
    // Used to query and update available stock.
    public DbSet<InventoryItem> InventoryItems { get; set; }

    // Provides access to stock reservations associated with orders.
    public DbSet<StockReservation> StockReservations { get; set; }

    // Provides access to individual items within stock reservations.
    public DbSet<StockReservationItem> StockReservationItems { get; set; }


    // Configures database relationships, indexes and constraints.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure inventory items.
        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(i => i.Id);

            // A seller can only have one inventory entry per book.
            entity.HasIndex(i => new { i.BookId, i.SellerId })
                .IsUnique();

            // Prevent negative stock quantities at database level.
            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_InventoryItem_AvailableQuantity",
                    "\"AvailableQuantity\" >= 0"));
        });

        // Configure stock reservations.
        modelBuilder.Entity<StockReservation>(entity =>
        {
            entity.HasKey(r => r.Id);

            // Prevent multiple reservations for the same order.
            entity.HasIndex(r => r.OrderId)
                .IsUnique();
        });

        // Configure individual reservation items.
        modelBuilder.Entity<StockReservationItem>(entity =>
        {
            entity.HasKey(i => i.Id);

            // A reservation can contain multiple reservation items.
            entity.HasOne(i => i.Reservation)
                .WithMany(r => r.Items)
                .HasForeignKey(i => i.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Multiple reservation items can reference the same inventory item.
            entity.HasOne(i => i.InventoryItem)
                .WithMany()
                .HasForeignKey(i => i.InventoryItemId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate inventory entries within a reservation.
            entity.HasIndex(i => new
            {
                i.ReservationId,
                i.InventoryItemId
            }).IsUnique();

            // A reservation item must contain a positive quantity.
            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_StockReservationItem_Quantity",
                    "\"Quantity\" > 0"));
        });
    }

}

