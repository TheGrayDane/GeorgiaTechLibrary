namespace WarehouseService.Models;

public class StockReservationItem
{
    public Guid Id { get; set; }

    public Guid ReservationId { get; set; }

    public StockReservation Reservation { get; set; } = null!;

    public Guid InventoryItemId { get; set; }

    public InventoryItem InventoryItem { get; set; } = null!;

    public int Quantity { get; set; }
}