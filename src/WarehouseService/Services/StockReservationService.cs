using WarehouseService.Data;
using WarehouseService.DTOs;
using WarehouseService.Models;
using WarehouseService.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using WarehouseService.Services;

namespace WarehouseService.Services;

public class StockReservationService
{
    private readonly WarehouseDbContext _dbContext;
    private readonly OrderMessageValidator _validator;

    public StockReservationService(WarehouseDbContext dbContext, OrderMessageValidator validator)
    {
        // Inject dependencies to separate database access
        // and message validation from reservation logic.
        _dbContext = dbContext;
        _validator = validator;
    }

    private int CalculateReservedQuantity(int requestedQuantity, int availableQuantity)
    {
        // Reserve the requested quantity when sufficient
        // inventory is available.
        if (availableQuantity >= requestedQuantity)
        {
            return requestedQuantity;
        }
        else
        {
            // Allow partial fulfillment when inventory
            // cannot satisfy the entire requested quantity.
            return availableQuantity;
        }
    }

    private ReservationStatus CalculateReservationStatus(int totalRequestedQuantity, int totalReservedQuantity)
    {
        // Reject the reservation when no items can be reserved.
        if (totalReservedQuantity == 0)
        {
            return ReservationStatus.Rejected;
        }
        else if (totalReservedQuantity == totalRequestedQuantity)
        {
            return ReservationStatus.Fulfilled;
        }
        else
        {
            // Some items were reserved, but the complete
            // order could not be fulfilled.
            return ReservationStatus.PartiallyFulfilled;
        }
    }

    public async Task<StockReservation> ReserveStockAsync(OrderMessageDto message, CancellationToken cancellationToken = default)
    {
        // Validate the message before performing database operations.
        List<string> errors = _validator.Validate(message);

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors));
        }

        OrderBodyDto order = message.Envelope.Body;

        try
        {
            return await ExecuteReservationAsync(order, cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicateOrderException(exception))
        {
            // Discard tracked changes from the failed transaction.
            _dbContext.ChangeTracker.Clear();

            // Retrieve the reservation committed by the competing transaction.
            StockReservation? existingReservation = await FindExistingReservationAsync(order.OrderId, cancellationToken);

            if (existingReservation == null)
            {
                throw;
            }

            // Prevent conflicting requests from reusing the same OrderId.
            if (ReservationMatchesOrder(existingReservation, order) == false)
            {
                throw new InvalidOperationException("OrderId already exists with different order lines.");
            }

            return existingReservation;
        }
        catch
        {
            // Discard tracked changes before propagating unexpected failures.
            _dbContext.ChangeTracker.Clear();

            throw;
        }
    }

    private async Task<StockReservation> ExecuteReservationAsync(OrderBodyDto order, CancellationToken cancellationToken)
    {
        // Group inventory updates and reservation records
        // into a single atomic database transaction.
        await using IDbContextTransaction transaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Check whether the order has already been processed.
        StockReservation? existingReservation =
            await FindExistingReservationAsync(order.OrderId, cancellationToken);

        if (existingReservation != null)
        {
            // Reject conflicting requests that reuse an existing OrderId.
            if (ReservationMatchesOrder(existingReservation, order) == false)
            {
                throw new InvalidOperationException("OrderId already exists with different order lines.");
            }

            // Return the original result without modifying inventory again.
            return existingReservation;
        }

        // Lock all relevant inventory rows before processing
        // individual order lines.
        Dictionary<Guid, InventoryItem> lockedInventoryItems =
            await LockInventoryItemsAsync(order, cancellationToken);

        // Create a reservation associated with the incoming order.
        StockReservation reservation = new StockReservation
        {
            Id = Guid.NewGuid(),
            OrderId = order.OrderId,
            Status = ReservationStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        // Process all order lines and calculate the final status.
        ProcessOrderLines(order, reservation, lockedInventoryItems);

        // Register the reservation and its associated items.
        _dbContext.StockReservations.Add(reservation);

        // Persist all changes within the same transaction.
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Commit only after all database operations succeed.
        await transaction.CommitAsync(cancellationToken);

        return reservation;
    }

    private async Task<StockReservation?> FindExistingReservationAsync(Guid orderId, CancellationToken cancellationToken)
    {
        // Retrieve the existing reservation and its order lines
        // to support idempotent reservation processing.
        StockReservation? existingReservation =
            await _dbContext.StockReservations
                .Include(reservation => reservation.Items)
                .SingleOrDefaultAsync(reservation => reservation.OrderId == orderId, cancellationToken);

        return existingReservation;
    }

    private bool ReservationMatchesOrder(StockReservation reservation, OrderBodyDto order)
    {
        // Ensure that both orders contain the same number of lines.
        if (reservation.Items.Count != order.OrderLines.Count)
        {
            return false;
        }

        foreach (OrderLineDto orderLine in order.OrderLines)
        {
            bool matchingLineFound = false;

            foreach (StockReservationItem reservationItem in reservation.Items)
            {
                // Compare the original reservation request to prevent
                // conflicting orders from reusing the same OrderId.
                if (reservationItem.LineNumber == orderLine.LineNumber &&
                    reservationItem.ProductId == orderLine.ProductId &&
                    reservationItem.RequestedQuantity == orderLine.Quantity)
                {
                    matchingLineFound = true;
                    break;
                }
            }

            if (matchingLineFound == false)
            {
                return false;
            }
        }

        return true;
    }

    private async Task<InventoryItem?> FindAndLockInventoryItemAsync(Guid productId, CancellationToken cancellationToken)
    {
        // Lock the inventory row until the transaction ends
        // to prevent concurrent reservations from causing overselling.
        List<InventoryItem> inventoryItems =
            await _dbContext.InventoryItems
                .FromSqlInterpolated($"SELECT * FROM inventory_items WHERE product_id = {productId} FOR UPDATE")
                .ToListAsync(cancellationToken);

        if (inventoryItems.Count == 0)
        {
            return null;
        }

        return inventoryItems[0];
    }

    private async Task<Dictionary<Guid, InventoryItem>> LockInventoryItemsAsync(OrderBodyDto order, CancellationToken cancellationToken)
    {
        // Collect unique product IDs in a consistent order
        // to reduce the risk of database deadlocks.
        SortedSet<Guid> productIds = new SortedSet<Guid>();

        foreach (OrderLineDto orderLine in order.OrderLines)
        {
            productIds.Add(orderLine.ProductId);
        }

        Dictionary<Guid, InventoryItem> lockedInventoryItems =
            new Dictionary<Guid, InventoryItem>();

        foreach (Guid productId in productIds)
        {
            InventoryItem? inventoryItem =
                await FindAndLockInventoryItemAsync(productId, cancellationToken);

            if (inventoryItem != null)
            {
                lockedInventoryItems.Add(productId, inventoryItem);
            }
        }

        return lockedInventoryItems;
    }

    private int ProcessOrderLine(OrderLineDto orderLine, StockReservation reservation, Dictionary<Guid, InventoryItem> lockedInventoryItems)
    {
        int reservedQuantity = 0;
        Guid? inventoryItemId = null;

        // Use the previously locked inventory item to ensure
        // consistent stock updates within the transaction.
        if (lockedInventoryItems.TryGetValue(orderLine.ProductId, out InventoryItem? inventoryItem))
        {
            reservedQuantity = CalculateReservedQuantity(orderLine.Quantity, inventoryItem.AvailableQuantity);

            inventoryItem.AvailableQuantity -= reservedQuantity;

            inventoryItemId = inventoryItem.Id;
        }

        // Preserve the reservation outcome even when the
        // requested product is unavailable or does not exist.
        StockReservationItem reservationItem = new StockReservationItem
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            InventoryItemId = inventoryItemId,
            ProductId = orderLine.ProductId,
            LineNumber = orderLine.LineNumber,
            RequestedQuantity = orderLine.Quantity,
            ReservedQuantity = reservedQuantity
        };

        reservation.Items.Add(reservationItem);

        return reservedQuantity;
    }

    private void ProcessOrderLines(OrderBodyDto order, StockReservation reservation, Dictionary<Guid, InventoryItem> lockedInventoryItems)
    {
        int totalReservedQuantity = 0;

        // Process order lines in a deterministic order
        // when multiple lines reference the same product.
        List<OrderLineDto> sortedOrderLines = order.OrderLines
            .OrderBy(orderLine => orderLine.LineNumber)
            .ToList();

        foreach (OrderLineDto orderLine in sortedOrderLines)
        {
            int reservedQuantity = ProcessOrderLine(orderLine, reservation, lockedInventoryItems);

            totalReservedQuantity += reservedQuantity;
        }

        // Determine the final reservation status based
        // on the combined outcome of all order lines.
        reservation.Status = CalculateReservationStatus(order.QuantityTotal, totalReservedQuantity);
    }

    private bool IsDuplicateOrderException(DbUpdateException exception)
    {
        // Only handle unique violations related to the order ID.
        if (exception.InnerException is PostgresException postgresException)
        {
            if (postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
                postgresException.ConstraintName == "ux_reservation_order_id")
            {
                return true;
            }
        }

        return false;
    }

}