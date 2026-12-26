using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Modules.FloorTable.Services;

public sealed record FloorTableOperation(int StatusCode, object? Data = null, string? Message = null)
{
    public static FloorTableOperation Ok(object? data = null, string? message = null) => new(200, data, message);
    public static FloorTableOperation Created(object? data = null, string? message = null) => new(201, data, message);
    public static FloorTableOperation BadRequest(string message) => new(400, null, message);
    public static FloorTableOperation Conflict(string message) => new(409, null, message);
    public static FloorTableOperation NotFound() => new(404);
}

public sealed class FloorTableService(ISqlRepository db)
{
    public Task<List<Dictionary<string, object?>>> GetFloorsAsync(int restaurantId) =>
        db.QueryAsync(@"SELECT FloorId,FloorName AS Name,IsActive FROM dbo.Floors
WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1 ORDER BY SortOrder,FloorName",
            SqlDataAccess.P("@RestaurantId", restaurantId));

    public async Task<FloorTableOperation> CreateFloorAsync(int restaurantId, int userId, CreateFloorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
            return FloorTableOperation.BadRequest("Floor name is required and must be 100 characters or fewer.");

        var name = request.Name.Trim();
        var exists = await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.Floors WHERE RestaurantId=@RestaurantId AND FloorName=@Name AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name));
        if (Convert.ToInt32(exists) > 0)
            return FloorTableOperation.Conflict("A floor with this name already exists.");

        var id = Convert.ToInt32(await db.ScalarAsync(@"INSERT dbo.Floors(RestaurantId,FloorName,SortOrder,IsActive,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.FloorId VALUES(@RestaurantId,@Name,0,1,@UserId,SYSUTCDATETIME(),0)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name), SqlDataAccess.P("@UserId", userId)));
        return FloorTableOperation.Created(new { floorId = id });
    }

    public async Task<FloorTableOperation> UpdateFloorAsync(int restaurantId, int userId, int id, UpdateFloorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
            return FloorTableOperation.BadRequest("Invalid floor name.");

        var name = request.Name.Trim();
        var exists = await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.Floors WHERE RestaurantId=@RestaurantId AND FloorName=@Name AND FloorId<>@Id AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name), SqlDataAccess.P("@Id", id));
        if (Convert.ToInt32(exists) > 0)
            return FloorTableOperation.Conflict("A floor with this name already exists.");

        var affected = await db.ExecuteAsync(
            "UPDATE dbo.Floors SET FloorName=@Name,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE FloorId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Name", name), SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id),
            SqlDataAccess.P("@RestaurantId", restaurantId));
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Floor updated.");
    }

    public async Task<FloorTableOperation> DeleteFloorAsync(int restaurantId, int userId, int id)
    {
        var remaining = Convert.ToInt32(await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.Floors WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1",
            SqlDataAccess.P("@RestaurantId", restaurantId)));
        if (remaining <= 1)
            return FloorTableOperation.Conflict("At least one active floor must remain in the restaurant.");

        var used = Convert.ToInt32(await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantId=@RestaurantId AND FloorId=@Id AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Id", id)));
        if (used > 0)
            return FloorTableOperation.Conflict("Move or delete the floor tables first.");

        var affected = await db.ExecuteAsync(
            "UPDATE dbo.Floors SET IsDeleted=1,IsActive=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME() WHERE FloorId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Floor deleted.");
    }

    public Task<List<Dictionary<string, object?>>> GetTablesAsync(int restaurantId) =>
        db.QueryAsync(@"SELECT t.RestaurantTableId AS TableId,t.TableName AS Name,t.Capacity AS Seats,t.TableStatus AS Status,
t.FloorId,f.FloorName AS FloorName FROM dbo.RestaurantTables t INNER JOIN dbo.Floors f ON f.FloorId=t.FloorId AND f.RestaurantId=t.RestaurantId
WHERE t.RestaurantId=@RestaurantId AND t.IsDeleted=0 ORDER BY f.SortOrder,f.FloorName,t.TableName",
            SqlDataAccess.P("@RestaurantId", restaurantId));

    public async Task<FloorTableOperation> CreateTableAsync(int restaurantId, int userId, CreateTableRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 50 || request.Seats is < 1 or > 100)
            return FloorTableOperation.BadRequest("Table name is required and seats must be between 1 and 100.");

        var floor = await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.Floors WHERE FloorId=@Floor AND RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1",
            SqlDataAccess.P("@Floor", request.FloorId), SqlDataAccess.P("@RestaurantId", restaurantId));
        if (Convert.ToInt32(floor) == 0)
            return FloorTableOperation.BadRequest("Selected floor does not exist in this restaurant.");

        var name = request.Name.Trim();
        var duplicate = await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantId=@RestaurantId AND TableName=@Name AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name));
        if (Convert.ToInt32(duplicate) > 0)
            return FloorTableOperation.Conflict("A table with this name already exists in this restaurant.");

        var id = Convert.ToInt32(await db.ScalarAsync(@"INSERT dbo.RestaurantTables(RestaurantId,FloorId,TableName,Capacity,TableStatus,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.RestaurantTableId VALUES(@RestaurantId,@Floor,@Name,@Seats,'Available',@UserId,SYSUTCDATETIME(),0)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Floor", request.FloorId),
            SqlDataAccess.P("@Name", name), SqlDataAccess.P("@Seats", request.Seats), SqlDataAccess.P("@UserId", userId)));
        return FloorTableOperation.Created(new { tableId = id });
    }

    public async Task<FloorTableOperation> UpdateTableAsync(int restaurantId, int userId, int id, UpdateTableRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 50 || request.Seats is < 1 or > 100)
            return FloorTableOperation.BadRequest("Invalid table name or seats.");

        var floor = await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.Floors WHERE FloorId=@Floor AND RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1",
            SqlDataAccess.P("@Floor", request.FloorId), SqlDataAccess.P("@RestaurantId", restaurantId));
        if (Convert.ToInt32(floor) == 0)
            return FloorTableOperation.BadRequest("Selected floor does not exist in this restaurant.");

        var name = request.Name.Trim();
        var duplicate = await db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantId=@RestaurantId AND TableName=@Name AND RestaurantTableId<>@Id AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name), SqlDataAccess.P("@Id", id));
        if (Convert.ToInt32(duplicate) > 0)
            return FloorTableOperation.Conflict("A table with this name already exists.");

        var affected = await db.ExecuteAsync(@"UPDATE dbo.RestaurantTables SET TableName=@Name,Capacity=@Seats,FloorId=@Floor,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Name", name), SqlDataAccess.P("@Seats", request.Seats), SqlDataAccess.P("@Floor", request.FloorId),
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Table updated.");
    }

    public async Task<FloorTableOperation> DeleteTableAsync(int restaurantId, int userId, int id)
    {
        var inUse = await db.ScalarAsync(@"SELECT
(SELECT COUNT(1) FROM dbo.Orders WHERE RestaurantId=@RestaurantId AND RestaurantTableId=@Id AND IsDeleted=0 AND OrderStatus NOT IN('Completed','Cancelled'))+
(SELECT COUNT(1) FROM dbo.Reservations WHERE RestaurantId=@RestaurantId AND RestaurantTableId=@Id AND IsDeleted=0 AND ReservationStatus IN('Pending','Confirmed'))",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Id", id));
        if (Convert.ToInt32(inUse) > 0)
            return FloorTableOperation.Conflict("Table is linked to an active order or reservation.");

        var affected = await db.ExecuteAsync(
            "UPDATE dbo.RestaurantTables SET IsDeleted=1,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME() WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Table deleted.");
    }

    public async Task<FloorTableOperation> UpdateTableStatusAsync(int restaurantId, int userId, int id, UpdateStatusRequest request)
    {
        var allowed = new[] { "Available", "Occupied", "Reserved", "Cleaning", "OutOfService", "Order Placed", "Preparing", "Ready", "Served", "Dining", "Bill Pending" };
        if (!allowed.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
            return FloorTableOperation.BadRequest("Invalid table status.");

        var status = allowed.First(value => value.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
        var affected = await db.ExecuteAsync(
            "UPDATE dbo.RestaurantTables SET TableStatus=@Status,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Status", status), SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id),
            SqlDataAccess.P("@RestaurantId", restaurantId));
        return affected == 0 ? FloorTableOperation.NotFound() : FloorTableOperation.Ok(null, "Table status updated.");
    }
}
