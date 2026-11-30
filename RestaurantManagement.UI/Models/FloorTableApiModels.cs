namespace RestaurantManagement.UI.Models;

public sealed class FloorApiModel
{
    public Guid FloorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class TableApiModel
{
    public Guid TableId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Seats { get; set; }
    public string Status { get; set; } = "Available";
    public Guid FloorId { get; set; }
    public string FloorName { get; set; } = string.Empty;
}

public sealed class CreatedFloorApiModel
{
    public Guid FloorId { get; set; }
}

public sealed class CreatedTableApiModel
{
    public Guid TableId { get; set; }
}
