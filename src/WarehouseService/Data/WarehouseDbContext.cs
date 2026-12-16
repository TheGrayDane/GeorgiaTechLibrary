using Microsoft.EntityFrameworkCore;
using WarehouseService.Models;

namespace WarehouseService.Data;

// Represents the database context for Warehouse Service.
public class WarehouseDbContext : DbContext
{
    // Receives database configuration through dependency injection.
    public WarehouseDbContext(
        DbContextOptions<WarehouseDbContext> options)
        : base(options)
    {
    }

    // Provides access to the database entities.
    public DbSet<InventoryItem> InventoryItems { get; set; }

    public DbSet<StockReservation> StockReservations { get; set; }

    public DbSet<StockReservationItem> StockReservationItems { get; set; }

    // Configures the database model.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureInventoryItem(modelBuilder);
        ConfigureStockReservation(modelBuilder);
        ConfigureStockReservationItem(modelBuilder);
    }

    // Configures inventory items and stock constraints.
    private void ConfigureInventoryItem(ModelBuilder modelBuilder)
    {
        var inventory = modelBuilder.Entity<InventoryItem>();

        // Define the table and prevent negative stock.
        inventory.ToTable("inventory_items", table =>
        {
            table.HasCheckConstraint(
                "ck_inventory_available_quantity",
                "available_quantity >= 0");
        });

        // Define the primary key.
        inventory.HasKey(item => item.Id)
            .HasName("pk_inventory_items");

        // Map C# properties to PostgreSQL columns.
        inventory.Property(item => item.Id)
            .HasColumnName("id");

        inventory.Property(item => item.ProductId)
            .HasColumnName("product_id");

        inventory.Property(item => item.BookId)
            .HasColumnName("book_id");

        inventory.Property(item => item.SellerId)
            .HasColumnName("seller_id");

        inventory.Property(item => item.AvailableQuantity)
            .HasColumnName("available_quantity");

        // Prevent duplicate product identifiers.
        inventory.HasIndex(item => item.ProductId)
            .IsUnique()
            .HasDatabaseName("ux_inventory_product_id");

        // Prevent duplicate listings of the same book by the same seller.
        inventory.HasIndex(item => new { item.BookId, item.SellerId })
            .IsUnique()
            .HasDatabaseName("ux_inventory_book_seller");
    }

    // Configures stock reservations associated with orders.
    private void ConfigureStockReservation(ModelBuilder modelBuilder)
    {
        var reservation = modelBuilder.Entity<StockReservation>();

        // Ensure that only valid reservation statuses are stored.
        reservation.ToTable("stock_reservations", table =>
        {
            table.HasCheckConstraint(
                "ck_reservation_status",
                "status IN (1, 2, 3, 4)");
        });

        // Define the primary key.
        reservation.HasKey(item => item.Id)
            .HasName("pk_stock_reservations");

        // Map C# properties to PostgreSQL columns.
        reservation.Property(item => item.Id)
            .HasColumnName("id");

        reservation.Property(item => item.OrderId)
            .HasColumnName("order_id");

        reservation.Property(item => item.Status)
            .HasColumnName("status")
            .HasConversion<int>();

        reservation.Property(item => item.CreatedAt)
            .HasColumnName("created_at");

        // Prevent multiple reservations for the same order.
        // Supports idempotent order processing.
        reservation.HasIndex(item => item.OrderId)
            .IsUnique()
            .HasDatabaseName("ux_reservation_order_id");
    }

    // Configures individual reservation lines and their relationships.
    private void ConfigureStockReservationItem(ModelBuilder modelBuilder)
    {
        var reservationItem =
            modelBuilder.Entity<StockReservationItem>();

        // Enforce valid quantities and order line numbers.
        reservationItem.ToTable("stock_reservation_items", table =>
        {
            table.HasCheckConstraint(
                "ck_reservation_item_requested_quantity",
                "requested_quantity > 0");

            table.HasCheckConstraint(
                "ck_reservation_item_reserved_quantity",
                "reserved_quantity >= 0 AND reserved_quantity <= requested_quantity");

            table.HasCheckConstraint(
                "ck_reservation_item_line_number",
                "line_number > 0");

            // Unknown products cannot have reserved stock.
            table.HasCheckConstraint(
                "ck_reservation_item_inventory_required",
                "inventory_item_id IS NOT NULL OR reserved_quantity = 0");
        });

        // Define the primary key.
        reservationItem.HasKey(item => item.Id)
            .HasName("pk_stock_reservation_items");

        // Map C# properties to PostgreSQL columns.
        reservationItem.Property(item => item.Id)
            .HasColumnName("id");

        reservationItem.Property(item => item.ReservationId)
            .HasColumnName("reservation_id");

        reservationItem.Property(item => item.InventoryItemId)
            .HasColumnName("inventory_item_id");

        reservationItem.Property(item => item.ProductId)
            .HasColumnName("product_id");

        reservationItem.Property(item => item.LineNumber)
            .HasColumnName("line_number");

        reservationItem.Property(item => item.RequestedQuantity)
            .HasColumnName("requested_quantity");

        reservationItem.Property(item => item.ReservedQuantity)
            .HasColumnName("reserved_quantity");

        // Each reservation item belongs to one stock reservation.
        reservationItem.HasOne(item => item.Reservation)
            .WithMany(reservation => reservation.Items)
            .HasForeignKey(item => item.ReservationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_reservation_item_reservation");

        // A reservation item may reference an existing inventory item.
        // The relationship is optional because a product may not exist.
        reservationItem.HasOne(item => item.InventoryItem)
            .WithMany()
            .HasForeignKey(item => item.InventoryItemId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_reservation_item_inventory");

        // Prevent duplicate order lines within the same reservation.
        reservationItem.HasIndex(item => new
        {
            item.ReservationId,
            item.LineNumber
        })
            .IsUnique()
            .HasDatabaseName("ux_reservation_item_line");

        // Support efficient lookups through the inventory foreign key.
        reservationItem.HasIndex(item => item.InventoryItemId)
            .HasDatabaseName("ix_reservation_item_inventory_id");
    }
}