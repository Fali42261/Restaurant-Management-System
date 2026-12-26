using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;
using RestaurantManagement.API.Services;

namespace RestaurantManagement.API.Controllers;

[Authorize, Route("api/v1")]
public sealed class CatalogController(SqlDataAccess db, CatalogService catalog) : ApiControllerBase(db)
{
    [HttpGet("categories")]
    public async Task<IActionResult> Categories() => Success(await catalog.GetCategoriesAsync(CurrentRestaurantId));

    [HttpPost("categories"), Authorize(Roles="Owner,Manager")]
    public Task<IActionResult> CreateCategory(CategoryRequest request) =>
        ExecuteAsync(catalog.CreateCategoryAsync(CurrentRestaurantId, CurrentUserId, request));

    [HttpPut("categories/{id:int}"), Authorize(Roles="Owner,Manager")]
    public Task<IActionResult> UpdateCategory(int id, CategoryRequest request) =>
        ExecuteAsync(catalog.UpdateCategoryAsync(CurrentRestaurantId, CurrentUserId, id, request));

    [HttpDelete("categories/{id:int}"), Authorize(Roles="Owner,Manager")]
    public Task<IActionResult> DeleteCategory(int id) =>
        ExecuteAsync(catalog.DeleteCategoryAsync(CurrentRestaurantId, CurrentUserId, id));

    [HttpGet("products")]
    public async Task<IActionResult> Products([FromQuery]string? search,[FromQuery]int? categoryId,[FromQuery]int pageNumber=1,[FromQuery]int pageSize=25) =>
        Success(await catalog.GetProductsAsync(CurrentRestaurantId, search, categoryId, pageNumber, pageSize));

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> Product(int id)
    {
        var product = await catalog.GetProductAsync(CurrentRestaurantId, id);
        return product is null ? NotFound() : Success(product);
    }

    [HttpPost("products"), Authorize(Roles="Owner,Manager")]
    public Task<IActionResult> CreateProduct(CreateProductRequest request) =>
        ExecuteAsync(catalog.CreateProductAsync(CurrentRestaurantId, CurrentUserId, request));

    [HttpPut("products/{id:int}"), Authorize(Roles="Owner,Manager")]
    public Task<IActionResult> UpdateProduct(int id, CreateProductRequest request) =>
        ExecuteAsync(catalog.UpdateProductAsync(CurrentRestaurantId, CurrentUserId, id, request));

    [HttpPut("products/{id:int}/availability"), Authorize(Roles="Owner,Manager")]
    public Task<IActionResult> SetProductAvailability(int id, ProductAvailabilityRequest request) =>
        ExecuteAsync(catalog.SetProductAvailabilityAsync(CurrentRestaurantId, CurrentUserId, id, request));

    [HttpDelete("products/{id:int}"), Authorize(Roles="Owner,Manager")]
    public Task<IActionResult> DeleteProduct(int id) =>
        ExecuteAsync(catalog.DeleteProductAsync(CurrentRestaurantId, CurrentUserId, id));

    private IActionResult Map(CatalogOperation operation) => operation.StatusCode switch
    {
        200 => Success(operation.Data, operation.Message ?? "Success"),
        201 => CreatedResult(operation.Data, operation.Message ?? "Created"),
        400 => BadRequest(new { success=false, message=operation.Message }),
        404 => NotFound(),
        409 => Conflict(new { success=false, message=operation.Message }),
        _ => StatusCode(operation.StatusCode, new { success=false, message=operation.Message })
    };

    private Task<IActionResult> ExecuteAsync(Task<CatalogOperation> operation) => ExecuteCoreAsync(operation);

    private async Task<IActionResult> ExecuteCoreAsync(Task<CatalogOperation> operation) => Map(await operation);
}

public sealed record CategoryRequest(string Name,int SortOrder=0,bool IsActive=true);
public sealed record ProductAvailabilityRequest(bool IsAvailable);
