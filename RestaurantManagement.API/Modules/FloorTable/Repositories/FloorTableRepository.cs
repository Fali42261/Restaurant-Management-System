using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Modules.FloorTable.Repositories;

public interface IFloorTableRepository
{
    Task<List<Dictionary<string, object?>>> GetFloorsAsync(int restaurantId);
    Task<object?> FindFloorByNameAsync(int restaurantId, string name, int? excludingId = null);
    Task<int> CreateFloorAsync(int restaurantId, int userId, string name);
    Task<int> UpdateFloorAsync(int restaurantId, int userId, int id, string name);
    Task<int> CountActiveFloorsAsync(int restaurantId);
    Task<int> CountTablesOnFloorAsync(int restaurantId, int floorId);
    Task<int> DeleteFloorAsync(int restaurantId, int userId, int id);
    Task<List<Dictionary<string, object?>>> GetTablesAsync(int restaurantId);
    Task<int> IsActiveFloorAsync(int restaurantId, int floorId);
    Task<object?> FindTableByNameAsync(int restaurantId, string name, int? excludingId = null);
    Task<int> CreateTableAsync(int restaurantId, int userId, CreateTableRequest request);
    Task<int> UpdateTableAsync(int restaurantId, int userId, int id, UpdateTableRequest request);
    Task<int> CountActiveReferencesAsync(int restaurantId, int tableId);
    Task<int> DeleteTableAsync(int restaurantId, int userId, int id);
    Task<int> UpdateTableStatusAsync(int restaurantId, int userId, int id, string status);
}

public sealed class FloorTableRepository(ISqlRepository sql) : IFloorTableRepository
{
    public Task<List<Dictionary<string, object?>>> GetFloorsAsync(int restaurantId) =>
        sql.QueryAsync(@"SELECT FloorId,FloorName AS Name,IsActive FROM dbo.Floors
WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1 ORDER BY SortOrder,FloorName",
            SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<object?> FindFloorByNameAsync(int restaurantId, string name, int? excludingId = null) =>
        sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.Floors
WHERE RestaurantId=@RestaurantId AND FloorName=@Name AND IsDeleted=0 AND (@Id IS NULL OR FloorId<>@Id)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name), SqlDataAccess.P("@Id", System.Data.SqlDbType.Int, excludingId));

    public async Task<int> CreateFloorAsync(int restaurantId, int userId, string name) =>
        Convert.ToInt32(await sql.ScalarAsync(@"INSERT dbo.Floors(RestaurantId,FloorName,SortOrder,IsActive,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.FloorId VALUES(@RestaurantId,@Name,0,1,@UserId,SYSUTCDATETIME(),0)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name), SqlDataAccess.P("@UserId", userId)));

    public Task<int> UpdateFloorAsync(int restaurantId, int userId, int id, string name) =>
        sql.ExecuteAsync(@"UPDATE dbo.Floors SET FloorName=@Name,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE FloorId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Name", name), SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public async Task<int> CountActiveFloorsAsync(int restaurantId) =>
        Convert.ToInt32(await sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.Floors
WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1", SqlDataAccess.P("@RestaurantId", restaurantId)));

    public async Task<int> CountTablesOnFloorAsync(int restaurantId, int floorId) =>
        Convert.ToInt32(await sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.RestaurantTables
WHERE RestaurantId=@RestaurantId AND FloorId=@Id AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Id", floorId)));

    public Task<int> DeleteFloorAsync(int restaurantId, int userId, int id) =>
        sql.ExecuteAsync(@"UPDATE dbo.Floors SET IsDeleted=1,IsActive=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME()
WHERE FloorId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<List<Dictionary<string, object?>>> GetTablesAsync(int restaurantId) =>
        sql.QueryAsync(@"SELECT t.RestaurantTableId AS TableId,t.TableName AS Name,t.Capacity AS Seats,t.TableStatus AS Status,
t.FloorId,f.FloorName AS FloorName FROM dbo.RestaurantTables t
INNER JOIN dbo.Floors f ON f.FloorId=t.FloorId AND f.RestaurantId=t.RestaurantId
WHERE t.RestaurantId=@RestaurantId AND t.IsDeleted=0 ORDER BY f.SortOrder,f.FloorName,t.TableName",
            SqlDataAccess.P("@RestaurantId", restaurantId));

    public async Task<int> IsActiveFloorAsync(int restaurantId, int floorId) =>
        Convert.ToInt32(await sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.Floors
WHERE FloorId=@Floor AND RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1",
            SqlDataAccess.P("@Floor", floorId), SqlDataAccess.P("@RestaurantId", restaurantId)));

    public Task<object?> FindTableByNameAsync(int restaurantId, string name, int? excludingId = null) =>
        sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.RestaurantTables
WHERE RestaurantId=@RestaurantId AND TableName=@Name AND IsDeleted=0 AND (@Id IS NULL OR RestaurantTableId<>@Id)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name), SqlDataAccess.P("@Id", System.Data.SqlDbType.Int, excludingId));

    public async Task<int> CreateTableAsync(int restaurantId, int userId, CreateTableRequest request) =>
        Convert.ToInt32(await sql.ScalarAsync(@"INSERT dbo.RestaurantTables(RestaurantId,FloorId,TableName,Capacity,TableStatus,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.RestaurantTableId VALUES(@RestaurantId,@Floor,@Name,@Seats,'Available',@UserId,SYSUTCDATETIME(),0)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Floor", request.FloorId),
            SqlDataAccess.P("@Name", request.Name.Trim()), SqlDataAccess.P("@Seats", request.Seats), SqlDataAccess.P("@UserId", userId)));

    public Task<int> UpdateTableAsync(int restaurantId, int userId, int id, UpdateTableRequest request) =>
        sql.ExecuteAsync(@"UPDATE dbo.RestaurantTables SET TableName=@Name,Capacity=@Seats,FloorId=@Floor,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Name", request.Name.Trim()), SqlDataAccess.P("@Seats", request.Seats), SqlDataAccess.P("@Floor", request.FloorId),
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public async Task<int> CountActiveReferencesAsync(int restaurantId, int tableId) =>
        Convert.ToInt32(await sql.ScalarAsync(@"SELECT
(SELECT COUNT(1) FROM dbo.Orders WHERE RestaurantId=@RestaurantId AND RestaurantTableId=@Id AND IsDeleted=0 AND OrderStatus NOT IN('Completed','Cancelled'))+
(SELECT COUNT(1) FROM dbo.Reservations WHERE RestaurantId=@RestaurantId AND RestaurantTableId=@Id AND IsDeleted=0 AND ReservationStatus IN('Pending','Confirmed'))",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Id", tableId)));

    public Task<int> DeleteTableAsync(int restaurantId, int userId, int id) =>
        sql.ExecuteAsync(@"UPDATE dbo.RestaurantTables SET IsDeleted=1,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME()
WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<int> UpdateTableStatusAsync(int restaurantId, int userId, int id, string status) =>
        sql.ExecuteAsync(@"UPDATE dbo.RestaurantTables SET TableStatus=@Status,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Status", status), SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));
}
