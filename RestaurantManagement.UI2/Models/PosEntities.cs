using SQLite;

namespace RestaurantManagement.UI2.Models;

[Table("PosOrders")]
public sealed class PosOrder
{
    [PrimaryKey] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Indexed] public string OwnerId { get; set; } = string.Empty;
    [Indexed] public string OrderNumber { get; set; } = string.Empty;
    [Indexed] public string OrderType { get; set; } = "DineIn";
    public string? TableId { get; set; }
    public string? CustomerName { get; set; }
    public string Status { get; set; } = "Placed";
    public long SubtotalMinor { get; set; }
    public long TaxMinor { get; set; }
    public long DiscountMinor { get; set; }
    public long TotalMinor { get; set; }
    public string Currency { get; set; } = "INR";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public string SyncStatus { get; set; } = "Pending";
}

[Table("PosOrderItems")]
public sealed class PosOrderItem
{
    [PrimaryKey] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Indexed] public string OrderId { get; set; } = string.Empty;
    public string MenuItemId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string FoodType { get; set; } = "Veg";
    public int Quantity { get; set; }
    public long UnitPriceMinor { get; set; }
    public long LineTotalMinor { get; set; }
    public string? Variant { get; set; }
    public string? AddOnsJson { get; set; }
    public string? Notes { get; set; }
}


[Table("PosBills")]
public sealed class PosBill
{
    [PrimaryKey] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Indexed] public string OwnerId { get; set; } = string.Empty;
    [Indexed] public string OrderId { get; set; } = string.Empty;
    [Indexed] public string BillNumber { get; set; } = string.Empty;
    public long SubtotalMinor { get; set; }
    public long TaxMinor { get; set; }
    public long DiscountMinor { get; set; }
    public long TotalMinor { get; set; }
    public string Status { get; set; } = "Issued";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public string SyncStatus { get; set; } = "Pending";
}

[Table("PosPayments")]
public sealed class PosPayment
{
    [PrimaryKey] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Indexed] public string OrderId { get; set; } = string.Empty;
    public string Method { get; set; } = "Cash";
    public long AmountMinor { get; set; }
    public string Status { get; set; } = "Pending";
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

[Table("PosKotTickets")]
public sealed class PosKotTicket
{
    [PrimaryKey] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Indexed] public string OwnerId { get; set; } = string.Empty;
    [Indexed] public string OrderId { get; set; } = string.Empty;
    public string TicketNumber { get; set; } = string.Empty;
    public string KitchenStation { get; set; } = "Main";
    public string Status { get; set; } = "Pending";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}
