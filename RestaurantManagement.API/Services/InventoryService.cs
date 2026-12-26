using RestaurantManagement.API.Models;
using RestaurantManagement.API.Repositories;

namespace RestaurantManagement.API.Services;

public sealed record InventoryOperation(int StatusCode, object? Data = null, string? Message = null)
{
    public static InventoryOperation Ok(object? data = null, string? message = null) => new(200, data, message);
    public static InventoryOperation Created(object? data) => new(201, data);
    public static InventoryOperation Bad(string message) => new(400, null, message);
    public static InventoryOperation NotFound() => new(404);
    public static InventoryOperation Conflict(string message) => new(409, null, message);
}

public sealed class InventoryService(IInventoryRepository repository)
{
    public async Task<object> GetItemsAsync(int restaurantId, int pageNumber, int pageSize, string? search)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await repository.GetItemsAsync(restaurantId, page, size + 1, search?.Trim());
        var more = rows.Count > size;
        if (more) rows.RemoveAt(size);
        return new { items = rows, pageNumber = page, pageSize = size, hasMore = more };
    }

    public async Task<Dictionary<string, object?>?> GetItemAsync(int restaurantId, int id) =>
        (await repository.GetItemAsync(restaurantId, id)).FirstOrDefault();

    public async Task<InventoryOperation> AddItemAsync(int restaurantId, int userId, CreateInventoryItemRequest request)
    {
        var error = Validate(request.Name, request.Unit, request.OpeningStock, request.ReorderLevel, request.CostPrice);
        if (error is not null) return InventoryOperation.Bad(error);
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.CountByNameAsync(restaurantId, name)) > 0)
            return InventoryOperation.Conflict("An inventory item with this name already exists.");
        var id = await repository.CreateAsync(restaurantId, userId, request with { Name = name, Unit = request.Unit.Trim() });
        return InventoryOperation.Created(new { itemId = id });
    }

    public async Task<InventoryOperation> UpdateItemAsync(int restaurantId, int userId, int id, UpdateInventoryItemRequest request)
    {
        var error = Validate(request.Name, request.Unit, 0, request.ReorderLevel, request.CostPrice);
        if (error is not null) return InventoryOperation.Bad(error);
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.CountByNameAsync(restaurantId, name, id)) > 0)
            return InventoryOperation.Conflict("An inventory item with this name already exists.");
        return await repository.UpdateAsync(restaurantId, userId, id, request with { Name = name, Unit = request.Unit.Trim() }) == 0
            ? InventoryOperation.NotFound()
            : InventoryOperation.Ok(null, "Inventory item updated.");
    }

    public async Task<InventoryOperation> DeleteItemAsync(int restaurantId, int userId, int id) =>
        await repository.ArchiveAsync(restaurantId, userId, id) == 0
            ? InventoryOperation.NotFound()
            : InventoryOperation.Ok(null, "Inventory item archived.");

    public async Task<InventoryOperation> AddMovementAsync(int restaurantId, int userId, StockMovementRequest request)
    {
        var type = request.MovementType?.Trim().ToUpperInvariant();
        if (request.ItemId <= 0 || request.Quantity <= 0 || request.Quantity > 1000000000m ||
            (type != "IN" && type != "OUT") || request.Reference?.Length > 100 || request.Notes?.Length > 500)
            return InventoryOperation.Bad("Movement must be IN or OUT with a positive quantity; reference and notes are limited to 100 and 500 characters.");
        try
        {
            await repository.AddMovementAsync(restaurantId, userId, request with
            {
                MovementType = type!, Reference = request.Reference?.Trim(), Notes = request.Notes?.Trim()
            });
            return InventoryOperation.Ok(null, "Stock updated.");
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 51001)
        {
            return InventoryOperation.Bad(ex.Message);
        }
    }

    public async Task<object> GetMovementsAsync(int restaurantId, int pageNumber, int pageSize, int? itemId)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await repository.GetMovementsAsync(restaurantId, page, size + 1, itemId);
        var more = rows.Count > size;
        if (more) rows.RemoveAt(size);
        return new { items = rows, pageNumber = page, pageSize = size, hasMore = more };
    }

    private static string? Validate(string? name, string? unit, decimal stock, decimal reorder, decimal cost)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 160) return "Item name is required and must be 160 characters or fewer.";
        if (string.IsNullOrWhiteSpace(unit) || unit.Trim().Length > 30) return "Unit is required and must be 30 characters or fewer.";
        if (stock < 0 || reorder < 0 || cost < 0) return "Stock, reorder level and cost price cannot be negative.";
        return null;
    }
}
