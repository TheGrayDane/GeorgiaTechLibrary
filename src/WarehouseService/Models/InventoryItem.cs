namespace WarehouseService.Models
{
    public class InventoryItem
    {
        public Guid Id { get; set; }

        // Identifies the seller-specific product across services.
        public Guid ProductId { get; set; }

        // Identifies the book independently of the seller.
        public Guid BookId { get; set; }

        // Identifies the seller who owns the inventory.
        public Guid SellerId { get; set; }

        // Tracks the remaining quantity available for reservation.
        public int AvailableQuantity { get; set; }
    }
}