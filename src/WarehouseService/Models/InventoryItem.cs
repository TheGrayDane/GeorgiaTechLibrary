namespace WarehouseService.Models;

public class InventoryItem
{
    public Guid Id { get; set; }

    public Guid BookId { get; set; }

    public Guid SellerId { get; set; }

    public int AvailableQuantity { get; set; }
}