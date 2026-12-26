using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Controllers;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;
using RestaurantManagement.API.Modules.FloorTable.Services;

namespace RestaurantManagement.API.Modules.FloorTable.Controllers;

[Authorize]
[Route("api/v1")]
public sealed class FloorTableController(
    SqlDataAccess db,
    FloorTableService floorTables) : ApiControllerBase(db)
{
    [HttpGet("floors")]
    public async Task<IActionResult> Floors() => Success(await floorTables.GetFloorsAsync(CurrentRestaurantId));

    [HttpPost("floors"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> AddFloor(CreateFloorRequest request) =>
        ExecuteAsync(floorTables.CreateFloorAsync(CurrentRestaurantId, CurrentUserId, request));

    [HttpPut("floors/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> UpdateFloor(int id, UpdateFloorRequest request) =>
        ExecuteAsync(floorTables.UpdateFloorAsync(CurrentRestaurantId, CurrentUserId, id, request));

    [HttpDelete("floors/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> DeleteFloor(int id) =>
        ExecuteAsync(floorTables.DeleteFloorAsync(CurrentRestaurantId, CurrentUserId, id));

    [HttpGet("tables")]
    public async Task<IActionResult> Tables() => Success(await floorTables.GetTablesAsync(CurrentRestaurantId));

    [HttpPost("tables"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> AddTable(CreateTableRequest request) =>
        ExecuteAsync(floorTables.CreateTableAsync(CurrentRestaurantId, CurrentUserId, request));

    [HttpPut("tables/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> UpdateTable(int id, UpdateTableRequest request) =>
        ExecuteAsync(floorTables.UpdateTableAsync(CurrentRestaurantId, CurrentUserId, id, request));

    [HttpDelete("tables/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public Task<IActionResult> DeleteTable(int id) =>
        ExecuteAsync(floorTables.DeleteTableAsync(CurrentRestaurantId, CurrentUserId, id));

    [HttpPut("tables/{id:int}/status")]
    public Task<IActionResult> TableStatus(int id, UpdateStatusRequest request) =>
        ExecuteAsync(floorTables.UpdateTableStatusAsync(CurrentRestaurantId, CurrentUserId, id, request));

    private async Task<IActionResult> ExecuteAsync(Task<FloorTableOperation> operation)
    {
        var result = await operation;
        return result.StatusCode switch
        {
            201 => CreatedResult(result.Data, result.Message ?? "Created"),
            400 => BadRequest(new { success = false, message = result.Message }),
            404 => NotFound(),
            409 => Conflict(new { success = false, message = result.Message }),
            _ => Success(result.Data, result.Message ?? "Success")
        };
    }
}
