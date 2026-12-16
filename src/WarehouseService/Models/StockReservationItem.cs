namespace WarehouseService.Models
{
    public class StockReservationItem
    {
        public Guid Id { get; set; }

        // Links the item to its stock reservation.
        public Guid ReservationId { get; set; }

        // Nullable because the requested product may not exist.
        public Guid? InventoryItemId { get; set; }

        // Identifies the requested product across services.
        public Guid ProductId { get; set; }

        // Identifies the original order line.
        public int LineNumber { get; set; }

        // Stores the original requested quantity.
        public int RequestedQuantity { get; set; }

        // Stores the actual reserved quantity.
        public int ReservedQuantity { get; set; }

        // Navigation properties for Entity Framework Core.
        public StockReservation Reservation { get; set; } = null!;

        public InventoryItem? InventoryItem { get; set; }
    }
}