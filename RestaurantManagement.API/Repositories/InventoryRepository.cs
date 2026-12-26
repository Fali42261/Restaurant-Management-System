using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Repositories;

public interface IInventoryRepository
{
    Task<List<Dictionary<string, object?>>> GetItemsAsync(int restaurantId, int page, int take, string? search);
    Task<List<Dictionary<string, object?>>> GetItemAsync(int restaurantId, int id);
    Task<object?> CountByNameAsync(int restaurantId, string name, int? excludingId = null);
    Task<int> CreateAsync(int restaurantId, int userId, CreateInventoryItemRequest request);
    Task<int> UpdateAsync(int restaurantId, int userId, int id, UpdateInventoryItemRequest request);
    Task<int> ArchiveAsync(int restaurantId, int userId, int id);
    Task AddMovementAsync(int restaurantId, int userId, StockMovementRequest request);
    Task<List<Dictionary<string, object?>>> GetMovementsAsync(int restaurantId, int page, int take, int? itemId);
}

public sealed class InventoryRepository(ISqlRepository sql) : IInventoryRepository
{
    public Task<List<Dictionary<string, object?>>> GetItemsAsync(int restaurantId, int page, int take, string? search) =>
        sql.QueryProcedureAsync("dbo.usp_InventoryItems_ListPaged",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@PageNumber", page),
            SqlDataAccess.P("@PageSize", take), SqlDataAccess.P("@Search", string.IsNullOrWhiteSpace(search) ? null : search));

    public Task<List<Dictionary<string, object?>>> GetItemAsync(int restaurantId, int id) =>
        sql.QueryAsync(@"SELECT InventoryItemId AS ItemId, ItemName AS Name, UnitName AS Unit, CurrentStock, ReorderLevel, CostPrice, IsActive
FROM dbo.InventoryItems WHERE InventoryItemId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<object?> CountByNameAsync(int restaurantId, string name, int? excludingId = null) =>
        sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.InventoryItems WHERE RestaurantId=@RestaurantId AND ItemName=@Name AND IsDeleted=0
AND (@Id IS NULL OR InventoryItemId<>@Id)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name),
            SqlDataAccess.P("@Id", System.Data.SqlDbType.Int, excludingId));

    public async Task<int> CreateAsync(int restaurantId, int userId, CreateInventoryItemRequest request)
    {
        var rows = await sql.QueryAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @NewId TABLE(InventoryItemId INT);
INSERT dbo.InventoryItems(RestaurantId,ItemName,UnitName,CurrentStock,ReorderLevel,CostPrice,IsActive,CreatedBy)
OUTPUT inserted.InventoryItemId INTO @NewId
VALUES(@RestaurantId,@Name,@Unit,@Stock,@Reorder,@Cost,1,@UserId);
DECLARE @Id INT=(SELECT TOP(1) InventoryItemId FROM @NewId);
IF @Stock>0 INSERT dbo.StockMovements(RestaurantId,InventoryItemId,MovementType,Quantity,UnitCost,ReferenceNumber,Notes,CreatedBy)
VALUES(@RestaurantId,@Id,N'IN',@Stock,@Cost,N'Opening Stock',N'Initial stock',@UserId);
COMMIT TRANSACTION;
SELECT @Id AS ItemId;",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", request.Name),
            SqlDataAccess.P("@Unit", request.Unit), SqlDataAccess.P("@Stock", request.OpeningStock),
            SqlDataAccess.P("@Reorder", request.ReorderLevel), SqlDataAccess.P("@Cost", request.CostPrice),
            SqlDataAccess.P("@UserId", userId));
        return Convert.ToInt32(rows[0]["ItemId"]);
    }

    public Task<int> UpdateAsync(int restaurantId, int userId, int id, UpdateInventoryItemRequest request) =>
        sql.ExecuteAsync(@"UPDATE dbo.InventoryItems SET ItemName=@Name,UnitName=@Unit,ReorderLevel=@Reorder,CostPrice=@Cost,IsActive=@Active,
UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE InventoryItemId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@UserId", userId),
            SqlDataAccess.P("@Name", request.Name), SqlDataAccess.P("@Unit", request.Unit),
            SqlDataAccess.P("@Reorder", request.ReorderLevel), SqlDataAccess.P("@Cost", request.CostPrice),
            SqlDataAccess.P("@Active", request.IsActive));

    public Task<int> ArchiveAsync(int restaurantId, int userId, int id) =>
        sql.ExecuteAsync(@"UPDATE dbo.InventoryItems SET IsDeleted=1,IsActive=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME()
WHERE InventoryItemId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@UserId", userId));

    public Task AddMovementAsync(int restaurantId, int userId, StockMovementRequest request) =>
        sql.ExecuteAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.InventoryItems WITH (UPDLOCK,ROWLOCK)
SET CurrentStock=CurrentStock+@Change,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE InventoryItemId=@ItemId AND RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1 AND CurrentStock+@Change>=0;
IF @@ROWCOUNT=0 THROW 51001,'Item not found, inactive, or insufficient stock.',1;
INSERT dbo.StockMovements(RestaurantId,InventoryItemId,MovementType,Quantity,ReferenceNumber,Notes,CreatedBy)
VALUES(@RestaurantId,@ItemId,@Type,@Quantity,@Reference,@Notes,@UserId);
COMMIT TRANSACTION;",
            SqlDataAccess.P("@Change", request.MovementType == "IN" ? request.Quantity : -request.Quantity),
            SqlDataAccess.P("@ItemId", request.ItemId), SqlDataAccess.P("@RestaurantId", restaurantId),
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Type", request.MovementType),
            SqlDataAccess.P("@Quantity", request.Quantity), SqlDataAccess.P("@Reference", request.Reference),
            SqlDataAccess.P("@Notes", request.Notes));

    public Task<List<Dictionary<string, object?>>> GetMovementsAsync(int restaurantId, int page, int take, int? itemId) =>
        sql.QueryProcedureAsync("dbo.usp_StockMovements_ListPaged",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@PageNumber", page),
            SqlDataAccess.P("@PageSize", take), SqlDataAccess.P("@ItemId", itemId));
}
