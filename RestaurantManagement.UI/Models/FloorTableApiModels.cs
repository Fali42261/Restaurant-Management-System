namespace RestaurantManagement.UI.Models;

public sealed class FloorApiModel
{
    public int FloorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class TableApiModel
{
    public int TableId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Seats { get; set; }
    public string Status { get; set; } = "Available";
    public int FloorId { get; set; }
    public string FloorName { get; set; } = string.Empty;
}

public sealed class CreatedFloorApiModel
{
    public int FloorId { get; set; }
}

public sealed class CreatedTableApiModel
{
    public int TableId { get; set; }
}
