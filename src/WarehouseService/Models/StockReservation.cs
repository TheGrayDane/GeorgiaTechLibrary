namespace WarehouseService.Models;

public class StockReservation
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public ReservationStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<StockReservationItem> Items { get; set; }
        = new List<StockReservationItem>();
}