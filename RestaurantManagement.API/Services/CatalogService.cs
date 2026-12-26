using RestaurantManagement.API.Models;
using RestaurantManagement.API.Repositories;

namespace RestaurantManagement.API.Services;

public sealed record CatalogOperation(int StatusCode, object? Data = null, string? Message = null)
{
    public static CatalogOperation Ok(object? data = null, string? message = null) => new(200, data, message);
    public static CatalogOperation Created(object? data = null, string? message = null) => new(201, data, message);
    public static CatalogOperation BadRequest(string message) => new(400, null, message);
    public static CatalogOperation NotFound() => new(404);
    public static CatalogOperation Conflict(string message) => new(409, null, message);
}

public sealed class CatalogService(ICatalogRepository repository)
{
    public Task<List<Dictionary<string, object?>>> GetCategoriesAsync(int restaurantId) => repository.GetCategoriesAsync(restaurantId);

    public async Task<CatalogOperation> CreateCategoryAsync(int restaurantId, int userId, CategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120 || request.SortOrder < 0)
            return CatalogOperation.BadRequest("Category name is required (maximum 120 characters) and sort order cannot be negative.");
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.CountCategoryNameAsync(restaurantId, name)) > 0)
            return CatalogOperation.Conflict("A category with this name already exists in this restaurant.");
        var id = await repository.CreateCategoryAsync(restaurantId, userId, name, request.SortOrder);
        return CatalogOperation.Created(new { categoryId = id, name });
    }

    public async Task<CatalogOperation> UpdateCategoryAsync(int restaurantId, int userId, int id, CategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120 || request.SortOrder < 0)
            return CatalogOperation.BadRequest("Invalid category name or sort order.");
        var name = request.Name.Trim();
        if (Convert.ToInt32(await repository.CountCategoryNameAsync(restaurantId, name, id)) > 0)
            return CatalogOperation.Conflict("A category with this name already exists in this restaurant.");
        return await repository.UpdateCategoryAsync(restaurantId, userId, id, name, request.SortOrder, request.IsActive) == 0
            ? CatalogOperation.NotFound()
            : CatalogOperation.Ok(null, "Category updated.");
    }

    public async Task<CatalogOperation> DeleteCategoryAsync(int restaurantId, int userId, int id)
    {
        if (Convert.ToInt32(await repository.CountProductsInCategoryAsync(restaurantId, id)) > 0)
            return CatalogOperation.Conflict("Move or archive products in this category before deleting it.");
        return await repository.ArchiveCategoryAsync(restaurantId, userId, id) == 0
            ? CatalogOperation.NotFound()
            : CatalogOperation.Ok(null, "Category archived.");
    }

    public async Task<object> GetProductsAsync(int restaurantId, string? search, int? categoryId, int pageNumber, int pageSize)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await repository.GetProductsAsync(restaurantId, search, categoryId, (page - 1) * size, size + 1);
        var hasMore = rows.Count > size;
        if (hasMore) rows.RemoveAt(size);
        return new { items = rows, pageNumber = page, pageSize = size, hasMore };
    }

    public async Task<Dictionary<string, object?>?> GetProductAsync(int restaurantId, int id) =>
        (await repository.GetProductAsync(restaurantId, id)).FirstOrDefault();

    public async Task<CatalogOperation> CreateProductAsync(int restaurantId, int userId, CreateProductRequest request)
    {
        var category = await ValidateProductAsync(restaurantId, request);
        if (category.Error is not null) return CatalogOperation.BadRequest(category.Error);
        if (Convert.ToInt32(await repository.CountProductNameAsync(restaurantId, request.Name.Trim())) > 0)
            return CatalogOperation.Conflict("A product with this name already exists in this restaurant.");
        var id = await repository.CreateProductAsync(restaurantId, userId, request, category.CategoryId!.Value);
        return CatalogOperation.Created(new { productId = id });
    }

    public async Task<CatalogOperation> UpdateProductAsync(int restaurantId, int userId, int id, CreateProductRequest request)
    {
        var category = await ValidateProductAsync(restaurantId, request);
        if (category.Error is not null) return CatalogOperation.BadRequest(category.Error);
        if (Convert.ToInt32(await repository.CountProductNameAsync(restaurantId, request.Name.Trim(), id)) > 0)
            return CatalogOperation.Conflict("A product with this name already exists in this restaurant.");
        return await repository.UpdateProductAsync(restaurantId, userId, id, request, category.CategoryId!.Value) == 0
            ? CatalogOperation.NotFound()
            : CatalogOperation.Ok(null, "Product updated.");
    }

    public async Task<CatalogOperation> SetProductAvailabilityAsync(int restaurantId, int userId, int id, ProductAvailabilityRequest request) =>
        await repository.SetProductAvailabilityAsync(restaurantId, userId, id, request.IsAvailable) == 0
            ? CatalogOperation.NotFound()
            : CatalogOperation.Ok(null, "Product availability updated.");

    public async Task<CatalogOperation> DeleteProductAsync(int restaurantId, int userId, int id) =>
        await repository.ArchiveProductAsync(restaurantId, userId, id) == 0
            ? CatalogOperation.NotFound()
            : CatalogOperation.Ok(null, "Product archived.");

    private async Task<(int? CategoryId, string? Error)> ValidateProductAsync(int restaurantId, CreateProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160)
            return (null, "Product name is required and must be 160 characters or fewer.");
        if (request.Price <= 0 || request.Price > 999999999999m)
            return (null, "Product price must be greater than zero and within the supported range.");
        if (request.Description?.Length > 1000)
            return (null, "Product description cannot exceed 1000 characters.");
        if (string.IsNullOrWhiteSpace(request.Unit) || request.Unit.Trim().Length > 40)
            return (null, "Product unit is required and must be 40 characters or fewer.");
        if (request.ImageUrl?.Length > 1000 || (!string.IsNullOrWhiteSpace(request.ImageUrl) &&
            (!Uri.TryCreate(request.ImageUrl, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))))
            return (null, "Image URL must be a valid HTTP or HTTPS URL.");
        if (string.IsNullOrWhiteSpace(request.Category))
            return (null, "Select a category.");
        var categoryId = await repository.FindActiveCategoryIdAsync(restaurantId, request.Category.Trim());
        return categoryId is null ? (null, "Selected category does not exist or is inactive.") : (categoryId, null);
    }
}
