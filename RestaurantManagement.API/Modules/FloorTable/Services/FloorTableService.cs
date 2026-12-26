using RestaurantManagement.API.Models;
using RestaurantManagement.API.Modules.FloorTable.Repositories;

namespace RestaurantManagement.API.Modules.FloorTable.Services;

public sealed record FloorTableOperation(int StatusCode, object? Data = null, string? Message = null)
{
    public static FloorTableOperation Ok(object? data = null, string? message = null) => new(200, data, message);
    public static FloorTableOperation Created(object? data = null, string? message = null) => new(201, data, message);
    public static FloorTableOperation BadRequest(string message) => new(400, null, message);
    public static FloorTableOperation Conflict(string message) => new(409, null, message);
    public static FloorTableOperation NotFound() => new(404);
}

public sealed class FloorTableService(IFloorTableRepository repository)
{
    public Task<List<Dictionary<string, object?>>> GetFloorsAsync(int restaurantId) => repository.GetFloorsAsync(restaurantId);

    public async Task<FloorTableOperation> CreateFloorAsync(int restaurantId, int userId, CreateFloorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
            return FloorTableOperation.BadRequest("Floor name is required and must be 100 characters or fewer.");
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.FindFloorByNameAsync(restaurantId, name)) > 0)
            return FloorTableOperation.Conflict("A floor with this name already exists.");
        return FloorTableOperation.Created(new { floorId = await repository.CreateFloorAsync(restaurantId, userId, name) });
    }

    public async Task<FloorTableOperation> UpdateFloorAsync(int restaurantId, int userId, int id, UpdateFloorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
            return FloorTableOperation.BadRequest("Invalid floor name.");
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.FindFloorByNameAsync(restaurantId, name, id)) > 0)
            return FloorTableOperation.Conflict("A floor with this name already exists.");
        var affected = await repository.UpdateFloorAsync(restaurantId, userId, id, name);
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Floor updated.");
    }

    public async Task<FloorTableOperation> DeleteFloorAsync(int restaurantId, int userId, int id)
    {
        if (await repository.CountActiveFloorsAsync(restaurantId) <= 1)
            return FloorTableOperation.Conflict("At least one active floor must remain in the restaurant.");
        if (await repository.CountTablesOnFloorAsync(restaurantId, id) > 0)
            return FloorTableOperation.Conflict("Move or delete the floor tables first.");
        var affected = await repository.DeleteFloorAsync(restaurantId, userId, id);
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Floor deleted.");
    }

    public Task<List<Dictionary<string, object?>>> GetTablesAsync(int restaurantId) => repository.GetTablesAsync(restaurantId);

    public async Task<FloorTableOperation> CreateTableAsync(int restaurantId, int userId, CreateTableRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 50 || request.Seats is < 1 or > 100)
            return FloorTableOperation.BadRequest("Table name is required and seats must be between 1 and 100.");
        if (await repository.IsActiveFloorAsync(restaurantId, request.FloorId) == 0)
            return FloorTableOperation.BadRequest("Selected floor does not exist in this restaurant.");
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.FindTableByNameAsync(restaurantId, name)) > 0)
            return FloorTableOperation.Conflict("A table with this name already exists in this restaurant.");
        return FloorTableOperation.Created(new { tableId = await repository.CreateTableAsync(restaurantId, userId, request) });
    }

    public async Task<FloorTableOperation> UpdateTableAsync(int restaurantId, int userId, int id, UpdateTableRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 50 || request.Seats is < 1 or > 100)
            return FloorTableOperation.BadRequest("Invalid table name or seats.");
        if (await repository.IsActiveFloorAsync(restaurantId, request.FloorId) == 0)
            return FloorTableOperation.BadRequest("Selected floor does not exist in this restaurant.");
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.FindTableByNameAsync(restaurantId, name, id)) > 0)
            return FloorTableOperation.Conflict("A table with this name already exists.");
        var affected = await repository.UpdateTableAsync(restaurantId, userId, id, request);
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Table updated.");
    }

    public async Task<FloorTableOperation> DeleteTableAsync(int restaurantId, int userId, int id)
    {
        if (await repository.CountActiveReferencesAsync(restaurantId, id) > 0)
            return FloorTableOperation.Conflict("Table is linked to an active order or reservation.");
        var affected = await repository.DeleteTableAsync(restaurantId, userId, id);
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Table deleted.");
    }

    public async Task<FloorTableOperation> UpdateTableStatusAsync(int restaurantId, int userId, int id, UpdateStatusRequest request)
    {
        var allowed = new[] { "Available", "Occupied", "Reserved", "Cleaning", "OutOfService", "Order Placed", "Preparing", "Ready", "Served", "Dining", "Bill Pending" };
        if (!allowed.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
            return FloorTableOperation.BadRequest("Invalid table status.");
        var status = allowed.First(value => value.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
        var affected = await repository.UpdateTableStatusAsync(restaurantId, userId, id, status);
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Table status updated.");
    }
}
