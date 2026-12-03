namespace WarehouseService.Models
{
    public enum ReservationStatus
    {
        // The order is awaiting stock reservation.
        Pending = 1,

        // All requested books have been reserved.
        Fulfilled = 2,

        // Only some of the requested books have been reserved.
        PartiallyFulfilled = 3,

        // None of the requested books could be reserved.
        Rejected = 4
    }
}