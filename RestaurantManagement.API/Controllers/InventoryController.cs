using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles = "Owner,Manager,Staff"), Route("api/v1/inventory")]
public sealed class InventoryController(SqlDataAccess db) : ApiControllerBase(db)
{
    [HttpGet("items")]
    public async Task<IActionResult> Items([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25, [FromQuery] string? search = null)
    {
        if (CurrentRestaurantId <= 0) return Forbid();
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await Db.QueryProcedureAsync("dbo.usp_InventoryItems_ListPaged",
            P("@RestaurantId", CurrentRestaurantId), P("@PageNumber", page), P("@PageSize", size + 1),
            P("@Search", string.IsNullOrWhiteSpace(search) ? null : search.Trim()));
        var hasMore = rows.Count > size;
        if (hasMore) rows.RemoveAt(size);
        return Success(new { items = rows, pageNumber = page, pageSize = size, hasMore });
    }

    [HttpGet("items/{id:int}")]
    public async Task<IActionResult> Item(int id)
    {
        if (CurrentRestaurantId <= 0) return Forbid();
        var rows = await Db.QueryAsync(@"SELECT InventoryItemId AS ItemId, ItemName AS Name, UnitName AS Unit,
CurrentStock, ReorderLevel, CostPrice, IsActive
FROM dbo.InventoryItems
WHERE InventoryItemId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Id", id), P("@RestaurantId", CurrentRestaurantId));
        return rows.Count == 0 ? NotFound() : Success(rows[0]);
    }

    [HttpPost("items"), Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> AddItem(CreateInventoryItemRequest r)
    {
        if (CurrentRestaurantId <= 0 || CurrentUserId <= 0) return Forbid();
        var error = Validate(r.Name, r.Unit, r.OpeningStock, r.ReorderLevel, r.CostPrice);
        if (error is not null) return BadRequest(new { success = false, message = error });
        var name = r.Name.Trim();
        var duplicate = await Db.ScalarAsync(@"SELECT COUNT(1) FROM dbo.InventoryItems
WHERE RestaurantId=@RestaurantId AND ItemName=@Name AND IsDeleted=0",
            P("@RestaurantId", CurrentRestaurantId), P("@Name", name));
        if (Convert.ToInt32(duplicate) > 0)
            return Conflict(new { success = false, message = "An inventory item with this name already exists." });

        var rows = await Db.QueryAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @NewId TABLE(InventoryItemId INT);
INSERT dbo.InventoryItems(RestaurantId, ItemName, UnitName, CurrentStock, ReorderLevel, CostPrice, IsActive, CreatedBy)
OUTPUT inserted.InventoryItemId INTO @NewId
VALUES(@RestaurantId, @Name, @Unit, @Stock, @Reorder, @Cost, 1, @UserId);
DECLARE @Id INT=(SELECT TOP(1) InventoryItemId FROM @NewId);
IF @Stock>0
    INSERT dbo.StockMovements(RestaurantId, InventoryItemId, MovementType, Quantity, UnitCost, ReferenceNumber, Notes, CreatedBy)
    VALUES(@RestaurantId, @Id, N'IN', @Stock, @Cost, N'Opening Stock', N'Initial stock', @UserId);
COMMIT TRANSACTION;
SELECT @Id AS ItemId;",
            P("@RestaurantId", CurrentRestaurantId), P("@Name", name), P("@Unit", r.Unit.Trim()),
            P("@Stock", r.OpeningStock), P("@Reorder", r.ReorderLevel), P("@Cost", r.CostPrice), P("@UserId", CurrentUserId));
        return CreatedResult(new { itemId = Convert.ToInt32(rows[0]["ItemId"]) });
    }

    [HttpPut("items/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> UpdateItem(int id, UpdateInventoryItemRequest r)
    {
        if (CurrentRestaurantId <= 0 || CurrentUserId <= 0) return Forbid();
        var error = Validate(r.Name, r.Unit, 0, r.ReorderLevel, r.CostPrice);
        if (error is not null) return BadRequest(new { success = false, message = error });
        var duplicate = await Db.ScalarAsync(@"SELECT COUNT(1) FROM dbo.InventoryItems
WHERE RestaurantId=@RestaurantId AND ItemName=@Name AND InventoryItemId<>@Id AND IsDeleted=0",
            P("@RestaurantId", CurrentRestaurantId), P("@Name", r.Name.Trim()), P("@Id", id));
        if (Convert.ToInt32(duplicate) > 0)
            return Conflict(new { success = false, message = "An inventory item with this name already exists." });
        var n = await Db.ExecuteAsync(@"UPDATE dbo.InventoryItems
SET ItemName=@Name, UnitName=@Unit, ReorderLevel=@Reorder, CostPrice=@Cost, IsActive=@Active,
UpdatedBy=@UserId, UpdatedDate=SYSUTCDATETIME()
WHERE InventoryItemId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Id", id), P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId),
            P("@Name", r.Name.Trim()), P("@Unit", r.Unit.Trim()), P("@Reorder", r.ReorderLevel),
            P("@Cost", r.CostPrice), P("@Active", r.IsActive));
        return n == 0 ? NotFound() : Success(null, "Inventory item updated.");
    }

    [HttpDelete("items/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> DeleteItem(int id)
    {
        if (CurrentRestaurantId <= 0 || CurrentUserId <= 0) return Forbid();
        var n = await Db.ExecuteAsync(@"UPDATE dbo.InventoryItems
SET IsDeleted=1, IsActive=0, DeletedBy=@UserId, DeletedDate=SYSUTCDATETIME()
WHERE InventoryItemId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Id", id), P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId));
        return n == 0 ? NotFound() : Success(null, "Inventory item archived.");
    }

    [HttpPost("movements"), Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> Movement(StockMovementRequest r)
    {
        if (CurrentRestaurantId <= 0 || CurrentUserId <= 0) return Forbid();
        var type = r.MovementType?.Trim().ToUpperInvariant();
        if (r.ItemId <= 0 || r.Quantity <= 0 || r.Quantity > 1000000000m ||
            (type != "IN" && type != "OUT") || r.Reference?.Length > 100 || r.Notes?.Length > 500)
            return BadRequest(new { success = false, message = "Movement must be IN or OUT with a positive quantity; reference and notes are limited to 100 and 500 characters." });

        try
        {
            await Db.ExecuteAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.InventoryItems WITH (UPDLOCK, ROWLOCK)
SET CurrentStock=CurrentStock+@Change, UpdatedBy=@UserId, UpdatedDate=SYSUTCDATETIME()
WHERE InventoryItemId=@ItemId AND RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1
AND CurrentStock+@Change>=0;
IF @@ROWCOUNT=0 THROW 51001, 'Item not found, inactive, or insufficient stock.', 1;
INSERT dbo.StockMovements(RestaurantId, InventoryItemId, MovementType, Quantity, ReferenceNumber, Notes, CreatedBy)
VALUES(@RestaurantId, @ItemId, @Type, @Quantity, @Reference, @Notes, @UserId);
COMMIT TRANSACTION;",
                P("@Change", type == "IN" ? r.Quantity : -r.Quantity), P("@ItemId", r.ItemId),
                P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId), P("@Type", type),
                P("@Quantity", r.Quantity), P("@Reference", r.Reference?.Trim()), P("@Notes", r.Notes?.Trim()));
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 51001)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        return Success(null, "Stock updated.");
    }

    [HttpGet("movements")]
    public async Task<IActionResult> Movements([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25, [FromQuery] int? itemId = null)
    {
        if (CurrentRestaurantId <= 0) return Forbid();
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await Db.QueryProcedureAsync("dbo.usp_StockMovements_ListPaged",
            P("@RestaurantId", CurrentRestaurantId), P("@PageNumber", page), P("@PageSize", size + 1), P("@ItemId", itemId));
        var hasMore = rows.Count > size;
        if (hasMore) rows.RemoveAt(size);
        return Success(new { items = rows, pageNumber = page, pageSize = size, hasMore });
    }

    private static string? Validate(string? name, string? unit, decimal stock, decimal reorder, decimal cost)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 160) return "Item name is required and must be 160 characters or fewer.";
        if (string.IsNullOrWhiteSpace(unit) || unit.Trim().Length > 30) return "Unit is required and must be 30 characters or fewer.";
        if (stock < 0 || reorder < 0 || cost < 0) return "Stock, reorder level and cost price cannot be negative.";
        return null;
    }
}
