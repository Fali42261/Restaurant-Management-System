using System.Text.Json;
using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Core;

namespace RestaurantManagement.UI2.Services;

public sealed record PosOrderLineInput(string MenuItemId, string Name, string FoodType, int Quantity, decimal UnitPrice, string? Variant = null, string? AddOnsJson = null, string? Notes = null);
public sealed record CreatePosOrderInput(string OrderType, string? TableId, string? CustomerName, decimal TaxPercent, decimal Discount, IReadOnlyList<PosOrderLineInput> Items, string? PaymentMethod = null);
public interface IPosOrderService
{
    Task<PosOrder> CreateOrderAsync(CreatePosOrderInput input, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PosOrder>> GetOrdersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PosKotTicket>> GetKitchenTicketsAsync(CancellationToken cancellationToken = default);
    Task UpdateKotStatusAsync(string kotId, string status, CancellationToken cancellationToken = default);
}

public sealed class PosOrderService(ILocalDatabase database) : IPosOrderService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public async Task<PosOrder> CreateOrderAsync(CreatePosOrderInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        var ownerId = await SecureStorage.Default.GetAsync(ApiClientConfiguration.OwnerIdStorageKey);
        if (string.IsNullOrWhiteSpace(ownerId)) throw new UnauthorizedAccessException("Sign in before creating POS orders.");
        if (input.Items is null || input.Items.Count == 0) throw new ArgumentException("An order must contain at least one item.");
        if (input.Items.Any(x => string.IsNullOrWhiteSpace(x.Name) || x.Quantity < 1 || x.UnitPrice < 0 || x.FoodType is not ("Veg" or "Non-Veg") || (x.AddOnsJson is not null && !IsJson(x.AddOnsJson))))
            throw new ArgumentException("Each order item requires a name, positive quantity and non-negative price.");
        if (input.TaxPercent is < 0 or > 100 || input.Discount < 0) throw new ArgumentException("Tax or discount is invalid.");
        if (input.OrderType is not ("DineIn" or "Takeaway" or "Delivery" or "Online")) throw new ArgumentException("Unsupported order type.");
        if (input.OrderType == "DineIn" && string.IsNullOrWhiteSpace(input.TableId)) throw new ArgumentException("Select a table for dine-in orders.");

        static long Minor(decimal amount) => decimal.ToInt64(decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero));
        var items = input.Items.Select(x =>
        {
            var unit = Minor(x.UnitPrice);
            return new PosOrderItem { MenuItemId = x.MenuItemId, Name = x.Name.Trim(), FoodType = x.FoodType, Quantity = x.Quantity,
                UnitPriceMinor = unit, LineTotalMinor = checked(unit * x.Quantity), Variant = x.Variant, AddOnsJson = x.AddOnsJson, Notes = x.Notes };
        }).ToList();
        var subtotal = items.Sum(x => x.LineTotalMinor);
        var discount = Minor(input.Discount);
        if (discount > subtotal) throw new ArgumentException("Discount cannot exceed the subtotal.");
        var tax = Minor(decimal.Round((subtotal - discount) / 100m * input.TaxPercent / 100m, 2, MidpointRounding.AwayFromZero));
        var order = new PosOrder
        {
            OwnerId = ownerId,
            OrderNumber = $"SD-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
            OrderType = input.OrderType, TableId = input.TableId, CustomerName = input.CustomerName,
            SubtotalMinor = subtotal, TaxMinor = tax, DiscountMinor = discount, TotalMinor = checked(subtotal - discount + tax)
        };
        foreach (var item in items) item.OrderId = order.Id;
        var bill = new PosBill
        {
            OwnerId = ownerId, OrderId = order.Id, BillNumber = $"BILL-{order.OrderNumber}",
            SubtotalMinor = order.SubtotalMinor, TaxMinor = order.TaxMinor,
            DiscountMinor = order.DiscountMinor, TotalMinor = order.TotalMinor
        };
        var payment = string.IsNullOrWhiteSpace(input.PaymentMethod) ? null : new PosPayment
        {
            OrderId = order.Id, Method = input.PaymentMethod.Trim(), AmountMinor = order.TotalMinor,
            Status = string.Equals(input.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase) ? "Recorded" : "Pending"
        };
        var kot = new PosKotTicket { OwnerId = ownerId, OrderId = order.Id, TicketNumber = $"KOT-{order.OrderNumber}" };
        var payload = new { order, bill, items, payment, kot };
        var outbox = new OutboxMessage { OwnerId = ownerId, AggregateType = "PosOrder", AggregateId = order.Id, Operation = "CreateOrder", PayloadJson = JsonSerializer.Serialize(payload, JsonOptions) };
        await database.SaveOrderAggregateAsync(order, items, bill, payment, kot, outbox, cancellationToken);
        return order;
    }


    public async Task<IReadOnlyList<PosKotTicket>> GetKitchenTicketsAsync(CancellationToken cancellationToken = default)
    {
        var ownerId = await SecureStorage.Default.GetAsync(ApiClientConfiguration.OwnerIdStorageKey);
        if (string.IsNullOrWhiteSpace(ownerId)) return [];
        return await database.GetKotTicketsAsync(ownerId, cancellationToken);
    }

    public async Task UpdateKotStatusAsync(string kotId, string status, CancellationToken cancellationToken = default)
    {
        var allowed = new[] { "Pending", "Preparing", "Ready", "Served" };
        if (!allowed.Contains(status, StringComparer.Ordinal)) throw new ArgumentException("Invalid KOT status.");
        var ownerId = await SecureStorage.Default.GetAsync(ApiClientConfiguration.OwnerIdStorageKey);
        if (string.IsNullOrWhiteSpace(ownerId)) throw new UnauthorizedAccessException("Sign in before updating kitchen tickets.");
        var tickets = await database.GetKotTicketsAsync(ownerId, cancellationToken);
        var ticket = tickets.FirstOrDefault(x => x.Id == kotId) ?? throw new KeyNotFoundException("Kitchen ticket not found.");
        var validNext = ticket.Status switch
        {
            "Pending" => status == "Preparing",
            "Preparing" => status is "Ready" or "Pending",
            "Ready" => status == "Served",
            "Served" => false,
            _ => false
        };
        if (!validNext) throw new InvalidOperationException($"KOT cannot move from {ticket.Status} to {status}.");
        var previousStatus = ticket.Status;
        ticket.Status = status;
        ticket.UpdatedUtc = DateTime.UtcNow;
        var payload = new { kotId = ticket.Id, orderId = ticket.OrderId, previousStatus, status = ticket.Status, updatedAtUtc = ticket.UpdatedUtc };
        var outbox = new OutboxMessage { OwnerId = ownerId, AggregateType = "PosKotTicket", AggregateId = ticket.Id,
            Operation = "UpdateStatus", PayloadJson = JsonSerializer.Serialize(payload, JsonOptions) };
        await database.SaveKotStatusAsync(ticket, outbox, cancellationToken);
    }

    private static bool IsJson(string value)
    {
        try { using var document = JsonDocument.Parse(value); return document.RootElement.ValueKind == JsonValueKind.Array; }
        catch (JsonException) { return false; }
    }

    public async Task<IReadOnlyList<PosOrder>> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        var ownerId = await SecureStorage.Default.GetAsync(ApiClientConfiguration.OwnerIdStorageKey);
        if (string.IsNullOrWhiteSpace(ownerId)) return [];
        return await database.GetOrdersAsync(ownerId, cancellationToken);
    }
}
