namespace RestaurantManagement.UI.Models;

public sealed class InventoryItemsPage
{
    public List<InventoryItemDto> Items { get; set; } = [];
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public bool HasMore { get; set; }
}

public sealed class InventoryMovementsPage
{
    public List<StockMovementDto> Items { get; set; } = [];
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public bool HasMore { get; set; }
}

public sealed class InventoryItemDto
{
    public Guid ItemId { get; set; }
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal CurrentStock { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal CostPrice { get; set; }
    public bool IsActive { get; set; }

    public string StockText => $"{CurrentStock:0.###} {Unit}";
    public string ReorderText => $"Reorder at {ReorderLevel:0.###} {Unit}";
    public string CostText => $"₹{CostPrice:N2} / {Unit}";
    public string StockStatus => !IsActive ? "Inactive" : CurrentStock <= ReorderLevel ? "Low stock" : "In stock";
    public Microsoft.Maui.Graphics.Color StockStatusColor =>
        !IsActive ? Microsoft.Maui.Graphics.Color.FromArgb("#64748B") :
        CurrentStock <= ReorderLevel ? Microsoft.Maui.Graphics.Color.FromArgb("#B45309") :
        Microsoft.Maui.Graphics.Color.FromArgb("#15803D");
}

public sealed class CreatedInventoryItemDto
{
    public Guid ItemId { get; set; }
}

public sealed class StockMovementDto
{
    public Guid MovementId { get; set; }
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = "";
    public string MovementType { get; set; } = "";
    public decimal Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}
