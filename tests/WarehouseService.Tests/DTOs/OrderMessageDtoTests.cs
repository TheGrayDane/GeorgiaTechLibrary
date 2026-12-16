using System.Text.Json;
using WarehouseService.DTOs;
using WarehouseService.Models;

namespace WarehouseService.Tests.DTOs;

public class OrderMessageDtoTests
{
    [Fact]
    public void Deserialize_ValidOrderMessage_ReturnsCorrectOrderData()
    {
        // Arrange
        // Use a fixed JSON message matching the agreed contract
        // to ensure reproducible test results.
        string json = """
        {
          "messageId": "11111111-1111-1111-1111-111111111111",
          "envelope": {
            "header": {
              "timestamp": "2026-12-04T12:00:00Z",
              "senderId": "22222222-2222-2222-2222-222222222222",
              "senderType": "System",
              "messageType": "Order",
              "version": "1.0"
            },
            "body": {
              "ordreid": "33333333-3333-3333-3333-333333333333",
              "status": 3,
              "orderlinecount": 2,
              "quantitytotal": 20,
              "reservedtotal": 16,
              "totalamount": 2000,
              "totaldiscount": 0,
              "customer": {
                "customerid": "44444444-4444-4444-4444-444444444444",
                "name": "Test Customer",
                "address": "Test Street 10",
                "postalcode": "01234",
                "city": "Atlanta",
                "email": "customer@example.com",
                "phone": "+1234567890"
              },
              "shipment": {
                "provider": "55555555-5555-5555-5555-555555555555",
                "providername": "Test Shipment Provider",
                "name": "Test Customer",
                "address": "Delivery Street 20",
                "postalcode": "01234",
                "city": "Atlanta",
                "email": "customer@example.com",
                "phone": "+1234567890"
              },
              "ordrelines": [
                {
                  "linenumber": 1,
                  "productid": "66666666-6666-6666-6666-666666666666",
                  "quantity": 10,
                  "reserved": 10,
                  "price": 100,
                  "discount": 0
                },
                {
                  "linenumber": 2,
                  "productid": "77777777-7777-7777-7777-777777777777",
                  "quantity": 10,
                  "reserved": 6,
                  "price": 100,
                  "discount": 0
                }
              ]
            }
          }
        }
        """;

        // Act
        // Convert the incoming JSON message into C# objects.
        OrderMessageDto? message =
            JsonSerializer.Deserialize<OrderMessageDto>(json);

        // Assert
        // Verify that the message and its nested objects exist.
        Assert.NotNull(message);
        Assert.NotNull(message.Envelope);
        Assert.NotNull(message.Envelope.Header);
        Assert.NotNull(message.Envelope.Body);

        OrderHeaderDto header = message.Envelope.Header;
        OrderBodyDto body = message.Envelope.Body;

        // Verify message identity.
        Assert.Equal(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            message.MessageId);

        // Verify message metadata.
        Assert.Equal(
            DateTimeOffset.Parse("2026-12-04T12:00:00Z"),
            header.Timestamp);

        Assert.Equal(
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            header.SenderId);

        Assert.Equal("System", header.SenderType);
        Assert.Equal("Order", header.MessageType);
        Assert.Equal("1.0", header.Version);

        // Verify order identity and reservation information.
        Assert.Equal(
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            body.OrderId);

        Assert.Equal(
            ReservationStatus.PartiallyFulfilled,
            body.Status);

        Assert.Equal(2, body.OrderLineCount);
        Assert.Equal(20, body.QuantityTotal);
        Assert.Equal(16, body.ReservedTotal);
        Assert.Equal(2000m, body.TotalAmount);
        Assert.Equal(0m, body.TotalDiscount);

        // Verify customer information.
        Assert.NotNull(body.Customer);

        Assert.Equal(
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            body.Customer.CustomerId);

        Assert.Equal("Test Customer", body.Customer.Name);
        Assert.Equal("Test Street 10", body.Customer.Address);
        Assert.Equal("01234", body.Customer.PostalCode);
        Assert.Equal("Atlanta", body.Customer.City);
        Assert.Equal("customer@example.com", body.Customer.Email);
        Assert.Equal("+1234567890", body.Customer.Phone);

        // Verify shipment information.
        Assert.NotNull(body.Shipment);

        Assert.Equal(
            Guid.Parse("55555555-5555-5555-5555-555555555555"),
            body.Shipment.Provider);

        Assert.Equal("Test Shipment Provider", body.Shipment.ProviderName);
        Assert.Equal("Test Customer", body.Shipment.Name);
        Assert.Equal("Delivery Street 20", body.Shipment.Address);
        Assert.Equal("01234", body.Shipment.PostalCode);
        Assert.Equal("Atlanta", body.Shipment.City);
        Assert.Equal("customer@example.com", body.Shipment.Email);
        Assert.Equal("+1234567890", body.Shipment.Phone);

        // Verify that both order lines were deserialized.
        Assert.NotNull(body.OrderLines);
        Assert.Equal(2, body.OrderLines.Count);

        OrderLineDto firstLine = body.OrderLines[0];
        OrderLineDto secondLine = body.OrderLines[1];

        // Verify the fully fulfilled order line.
        Assert.Equal(1, firstLine.LineNumber);

        Assert.Equal(
            Guid.Parse("66666666-6666-6666-6666-666666666666"),
            firstLine.ProductId);

        Assert.Equal(10, firstLine.Quantity);
        Assert.Equal(10, firstLine.Reserved);
        Assert.Equal(100m, firstLine.Price);
        Assert.Equal(0m, firstLine.Discount);

        // Verify the partially fulfilled order line.
        Assert.Equal(2, secondLine.LineNumber);

        Assert.Equal(
            Guid.Parse("77777777-7777-7777-7777-777777777777"),
            secondLine.ProductId);

        Assert.Equal(10, secondLine.Quantity);
        Assert.Equal(6, secondLine.Reserved);
        Assert.Equal(100m, secondLine.Price);
        Assert.Equal(0m, secondLine.Discount);
    }

    [Fact]
    public void Serialize_ValidOrderMessage_ReturnsCorrectJson()
    {
        // Arrange
        // Create a complete order message with known values
        // to verify the outgoing JSON contract.
        OrderMessageDto message = new OrderMessageDto
        {
            MessageId = Guid.Parse(
                "11111111-1111-1111-1111-111111111111"),

            Envelope = new OrderEnvelopeDto
            {
                Header = new OrderHeaderDto
                {
                    Timestamp = DateTimeOffset.Parse(
                        "2026-12-04T12:00:00Z"),

                    SenderId = Guid.Parse(
                        "22222222-2222-2222-2222-222222222222"),

                    SenderType = "System",
                    MessageType = "Order",
                    Version = "1.0"
                },

                Body = new OrderBodyDto
                {
                    OrderId = Guid.Parse(
                        "33333333-3333-3333-3333-333333333333"),

                    Status = ReservationStatus.PartiallyFulfilled,
                    OrderLineCount = 2,
                    QuantityTotal = 20,
                    ReservedTotal = 16,
                    TotalAmount = 2000m,
                    TotalDiscount = 0m,

                    Customer = new CustomerDto
                    {
                        CustomerId = Guid.Parse(
                            "44444444-4444-4444-4444-444444444444"),

                        Name = "Test Customer",
                        Address = "Test Street 10",
                        PostalCode = "01234",
                        City = "Atlanta",
                        Email = "customer@example.com",
                        Phone = "+1234567890"
                    },

                    Shipment = new ShipmentDto
                    {
                        Provider = Guid.Parse(
                            "55555555-5555-5555-5555-555555555555"),

                        ProviderName = "Test Shipment Provider",
                        Name = "Test Customer",
                        Address = "Delivery Street 20",
                        PostalCode = "01234",
                        City = "Atlanta",
                        Email = "customer@example.com",
                        Phone = "+1234567890"
                    },

                    OrderLines = new List<OrderLineDto>
                {
                    new OrderLineDto
                    {
                        LineNumber = 1,
                        ProductId = Guid.Parse(
                            "66666666-6666-6666-6666-666666666666"),

                        Quantity = 10,
                        Reserved = 10,
                        Price = 100m,
                        Discount = 0m
                    },

                    new OrderLineDto
                    {
                        LineNumber = 2,
                        ProductId = Guid.Parse(
                            "77777777-7777-7777-7777-777777777777"),

                        Quantity = 10,
                        Reserved = 6,
                        Price = 100m,
                        Discount = 0m
                    }
                }
                }
            }
        };

        // Act
        // Convert the DTO into JSON and inspect the generated
        // structure independently of the DTO mapping.
        string json = JsonSerializer.Serialize(message);

        using JsonDocument document = JsonDocument.Parse(json);

        JsonElement root = document.RootElement;

        // Assert
        // Verify the message identity and envelope structure.
        Assert.Equal(
            message.MessageId,
            root.GetProperty("messageId").GetGuid());

        JsonElement envelope = root.GetProperty("envelope");
        JsonElement header = envelope.GetProperty("header");
        JsonElement body = envelope.GetProperty("body");

        // Verify message metadata.
        Assert.Equal(
            message.Envelope.Header.Timestamp,
            header.GetProperty("timestamp").GetDateTimeOffset());

        Assert.Equal(
            message.Envelope.Header.SenderId,
            header.GetProperty("senderId").GetGuid());

        Assert.Equal("System", header.GetProperty("senderType").GetString());
        Assert.Equal("Order", header.GetProperty("messageType").GetString());
        Assert.Equal("1.0", header.GetProperty("version").GetString());

        // Verify order data and reservation status.
        Assert.Equal(
            message.Envelope.Body.OrderId,
            body.GetProperty("ordreid").GetGuid());

        Assert.Equal(3, body.GetProperty("status").GetInt32());
        Assert.Equal(2, body.GetProperty("orderlinecount").GetInt32());
        Assert.Equal(20, body.GetProperty("quantitytotal").GetInt32());
        Assert.Equal(16, body.GetProperty("reservedtotal").GetInt32());
        Assert.Equal(2000m, body.GetProperty("totalamount").GetDecimal());
        Assert.Equal(0m, body.GetProperty("totaldiscount").GetDecimal());

        // Verify customer information.
        JsonElement customer = body.GetProperty("customer");

        Assert.Equal(
            message.Envelope.Body.Customer.CustomerId,
            customer.GetProperty("customerid").GetGuid());

        Assert.Equal("Test Customer", customer.GetProperty("name").GetString());
        Assert.Equal("Test Street 10", customer.GetProperty("address").GetString());
        Assert.Equal("01234", customer.GetProperty("postalcode").GetString());
        Assert.Equal("Atlanta", customer.GetProperty("city").GetString());
        Assert.Equal("customer@example.com", customer.GetProperty("email").GetString());
        Assert.Equal("+1234567890", customer.GetProperty("phone").GetString());

        // Verify shipment information.
        JsonElement shipment = body.GetProperty("shipment");

        Assert.Equal(
            message.Envelope.Body.Shipment.Provider,
            shipment.GetProperty("provider").GetGuid());

        Assert.Equal(
            "Test Shipment Provider",
            shipment.GetProperty("providername").GetString());

        Assert.Equal("Test Customer", shipment.GetProperty("name").GetString());
        Assert.Equal("Delivery Street 20", shipment.GetProperty("address").GetString());
        Assert.Equal("01234", shipment.GetProperty("postalcode").GetString());
        Assert.Equal("Atlanta", shipment.GetProperty("city").GetString());
        Assert.Equal("customer@example.com", shipment.GetProperty("email").GetString());
        Assert.Equal("+1234567890", shipment.GetProperty("phone").GetString());

        // Verify the order line collection.
        JsonElement orderLines = body.GetProperty("ordrelines");

        Assert.Equal(2, orderLines.GetArrayLength());

        JsonElement firstLine = orderLines[0];
        JsonElement secondLine = orderLines[1];

        // Verify the fully fulfilled order line.
        Assert.Equal(1, firstLine.GetProperty("linenumber").GetInt32());

        Assert.Equal(
            message.Envelope.Body.OrderLines[0].ProductId,
            firstLine.GetProperty("productid").GetGuid());

        Assert.Equal(10, firstLine.GetProperty("quantity").GetInt32());
        Assert.Equal(10, firstLine.GetProperty("reserved").GetInt32());
        Assert.Equal(100m, firstLine.GetProperty("price").GetDecimal());
        Assert.Equal(0m, firstLine.GetProperty("discount").GetDecimal());

        // Verify the partially fulfilled order line.
        Assert.Equal(2, secondLine.GetProperty("linenumber").GetInt32());

        Assert.Equal(
            message.Envelope.Body.OrderLines[1].ProductId,
            secondLine.GetProperty("productid").GetGuid());

        Assert.Equal(10, secondLine.GetProperty("quantity").GetInt32());
        Assert.Equal(6, secondLine.GetProperty("reserved").GetInt32());
        Assert.Equal(100m, secondLine.GetProperty("price").GetDecimal());
        Assert.Equal(0m, secondLine.GetProperty("discount").GetDecimal());
    }
}