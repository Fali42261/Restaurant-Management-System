using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;
using RestaurantManagement.API.Services;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles = "Owner,Manager,Staff"), Route("api/v1/inventory")]
public sealed class InventoryController(SqlDataAccess db, InventoryService inventory) : ApiControllerBase(db)
{
    [HttpGet("items")]
    public async Task<IActionResult> Items([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25, [FromQuery] string? search = null)
    {
        if (CurrentRestaurantId <= 0) return Forbid();
        return Success(await inventory.GetItemsAsync(CurrentRestaurantId, pageNumber, pageSize, search));
    }

    [HttpGet("items/{id:int}")]
    public async Task<IActionResult> Item(int id)
    {
        if (CurrentRestaurantId <= 0) return Forbid();
        var item = await inventory.GetItemAsync(CurrentRestaurantId, id);
        return item is null ? NotFound() : Success(item);
    }

    [HttpPost("items"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> AddItem(CreateInventoryItemRequest request) =>
        ExecuteAsync(inventory.AddItemAsync(CurrentRestaurantId, CurrentUserId, request));

    [HttpPut("items/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> UpdateItem(int id, UpdateInventoryItemRequest request) =>
        ExecuteAsync(inventory.UpdateItemAsync(CurrentRestaurantId, CurrentUserId, id, request));

    [HttpDelete("items/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> DeleteItem(int id) =>
        ExecuteAsync(inventory.DeleteItemAsync(CurrentRestaurantId, CurrentUserId, id));

    [HttpPost("movements"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> Movement(StockMovementRequest request) =>
        ExecuteAsync(inventory.AddMovementAsync(CurrentRestaurantId, CurrentUserId, request));

    [HttpGet("movements")]
    public async Task<IActionResult> Movements([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25, [FromQuery] int? itemId = null)
    {
        if (CurrentRestaurantId <= 0) return Forbid();
        return Success(await inventory.GetMovementsAsync(CurrentRestaurantId, pageNumber, pageSize, itemId));
    }

    private IActionResult Map(InventoryOperation result) => result.StatusCode switch
    {
        201 => CreatedResult(result.Data, result.Message),
        200 => Success(result.Data, result.Message ?? "Success"),
        400 => BadRequest(new { success = false, message = result.Message }),
        404 => NotFound(),
        409 => Conflict(new { success = false, message = result.Message }),
        _ => StatusCode(result.StatusCode, new { success = false, message = result.Message })
    };

    private async Task<IActionResult> ExecuteAsync(Task<InventoryOperation> operation) => Map(await operation);
}
