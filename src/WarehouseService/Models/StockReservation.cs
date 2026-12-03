namespace WarehouseService.Models
{
    public class StockReservation
    {
        public Guid Id { get; set; }

        // Links the reservation to the original order in Order Service.
        public Guid OrderId { get; set; }

        // Represents the overall outcome of the stock reservation.
        public ReservationStatus Status { get; set; }
            = ReservationStatus.Pending;

        // Records when the reservation was created.
        public DateTimeOffset CreatedAt { get; set; }

        // Contains the reservation result for each order line.
        public ICollection<StockReservationItem> Items { get; set; }
            = new List<StockReservationItem>();
    }
}