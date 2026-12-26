using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Repositories;

public interface ICatalogRepository
{
    Task<List<Dictionary<string, object?>>> GetCategoriesAsync(int restaurantId);
    Task<object?> CountCategoryNameAsync(int restaurantId, string name, int? excludingId = null);
    Task<int> CreateCategoryAsync(int restaurantId, int userId, string name, int sortOrder);
    Task<int> UpdateCategoryAsync(int restaurantId, int userId, int id, string name, int sortOrder, bool isActive);
    Task<object?> CountProductsInCategoryAsync(int restaurantId, int categoryId);
    Task<int> ArchiveCategoryAsync(int restaurantId, int userId, int id);
    Task<List<Dictionary<string, object?>>> GetProductsAsync(int restaurantId, string? search, int? categoryId, int offset, int pageSize);
    Task<List<Dictionary<string, object?>>> GetProductAsync(int restaurantId, int id);
    Task<object?> CountProductNameAsync(int restaurantId, string name, int? excludingId = null);
    Task<int?> FindActiveCategoryIdAsync(int restaurantId, string categoryName);
    Task<int> CreateProductAsync(int restaurantId, int userId, CreateProductRequest request, int categoryId);
    Task<int> UpdateProductAsync(int restaurantId, int userId, int id, CreateProductRequest request, int categoryId);
    Task<int> SetProductAvailabilityAsync(int restaurantId, int userId, int id, bool isAvailable);
    Task<int> ArchiveProductAsync(int restaurantId, int userId, int id);
}

public sealed class CatalogRepository(ISqlRepository sql) : ICatalogRepository
{
    public Task<List<Dictionary<string, object?>>> GetCategoriesAsync(int restaurantId) =>
        sql.QueryAsync(@"SELECT CategoryId, CategoryName AS Name, SortOrder, IsActive FROM dbo.Categories
WHERE RestaurantId=@RestaurantId AND IsDeleted=0 ORDER BY SortOrder, CategoryName",
            SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<object?> CountCategoryNameAsync(int restaurantId, string name, int? excludingId = null) =>
        sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.Categories WHERE RestaurantId=@RestaurantId AND CategoryName=@Name AND IsDeleted=0
AND (@Id IS NULL OR CategoryId<>@Id)", SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name),
            SqlDataAccess.P("@Id", System.Data.SqlDbType.Int, excludingId));

    public async Task<int> CreateCategoryAsync(int restaurantId, int userId, string name, int sortOrder) =>
        Convert.ToInt32(await sql.ScalarAsync(@"INSERT dbo.Categories(RestaurantId,CategoryName,SortOrder,IsActive,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.CategoryId VALUES(@RestaurantId,@Name,@SortOrder,1,@UserId,SYSUTCDATETIME(),0)",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name),
            SqlDataAccess.P("@SortOrder", sortOrder), SqlDataAccess.P("@UserId", userId)));

    public Task<int> UpdateCategoryAsync(int restaurantId, int userId, int id, string name, int sortOrder, bool isActive) =>
        sql.ExecuteAsync(@"UPDATE dbo.Categories SET CategoryName=@Name,SortOrder=@SortOrder,IsActive=@Active,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE CategoryId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Name", name), SqlDataAccess.P("@SortOrder", sortOrder), SqlDataAccess.P("@Active", isActive),
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<object?> CountProductsInCategoryAsync(int restaurantId, int categoryId) =>
        sql.ScalarAsync("SELECT COUNT(1) FROM dbo.Products WHERE RestaurantId=@RestaurantId AND CategoryId=@Id AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Id", categoryId));

    public Task<int> ArchiveCategoryAsync(int restaurantId, int userId, int id) =>
        sql.ExecuteAsync(@"UPDATE dbo.Categories SET IsDeleted=1,IsActive=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME()
WHERE CategoryId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<List<Dictionary<string, object?>>> GetProductsAsync(int restaurantId, string? search, int? categoryId, int offset, int pageSize) =>
        sql.QueryAsync(@"SELECT p.ProductId,p.CategoryId,c.CategoryName AS Category,p.ProductName AS Name,p.Description,p.Price,p.ImageUrl,p.Unit,p.IsAvailable,p.IsVeg
FROM dbo.Products p LEFT JOIN dbo.Categories c ON c.CategoryId=p.CategoryId AND c.RestaurantId=p.RestaurantId
WHERE p.RestaurantId=@RestaurantId AND p.IsDeleted=0
AND (@CategoryId IS NULL OR p.CategoryId=@CategoryId)
AND (@Search IS NULL OR p.ProductName LIKE '%'+@Search+'%' OR p.Description LIKE '%'+@Search+'%')
ORDER BY p.ProductName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@CategoryId", categoryId),
            SqlDataAccess.P("@Search", string.IsNullOrWhiteSpace(search) ? null : search.Trim()),
            SqlDataAccess.P("@Offset", offset), SqlDataAccess.P("@PageSize", pageSize));

    public Task<List<Dictionary<string, object?>>> GetProductAsync(int restaurantId, int id) =>
        sql.QueryAsync(@"SELECT p.ProductId,p.CategoryId,c.CategoryName AS Category,p.ProductName AS Name,p.Description,p.Price,p.ImageUrl,p.Unit,p.IsAvailable,p.IsVeg
FROM dbo.Products p LEFT JOIN dbo.Categories c ON c.CategoryId=p.CategoryId AND c.RestaurantId=p.RestaurantId
WHERE p.ProductId=@Id AND p.RestaurantId=@RestaurantId AND p.IsDeleted=0",
            SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<object?> CountProductNameAsync(int restaurantId, string name, int? excludingId = null) =>
        sql.ScalarAsync(@"SELECT COUNT(1) FROM dbo.Products WHERE RestaurantId=@RestaurantId AND ProductName=@Name AND IsDeleted=0
AND (@Id IS NULL OR ProductId<>@Id)", SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", name),
            SqlDataAccess.P("@Id", System.Data.SqlDbType.Int, excludingId));

    public async Task<int?> FindActiveCategoryIdAsync(int restaurantId, string categoryName)
    {
        var value = await sql.ScalarAsync(@"SELECT TOP(1) CategoryId FROM dbo.Categories
WHERE RestaurantId=@RestaurantId AND CategoryName=@Name AND IsActive=1 AND IsDeleted=0",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@Name", categoryName));
        return value is null or DBNull ? null : Convert.ToInt32(value);
    }

    public async Task<int> CreateProductAsync(int restaurantId, int userId, CreateProductRequest request, int categoryId) =>
        Convert.ToInt32(await sql.ScalarAsync(@"INSERT dbo.Products(RestaurantId,CategoryId,ProductName,Description,Price,ImageUrl,Unit,IsAvailable,IsVeg,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.ProductId VALUES(@RestaurantId,@CategoryId,@Name,@Description,@Price,@Image,@Unit,1,@IsVeg,@UserId,SYSUTCDATETIME(),0)",
            ProductParameters(restaurantId, userId, request, categoryId)));

    public Task<int> UpdateProductAsync(int restaurantId, int userId, int id, CreateProductRequest request, int categoryId) =>
        sql.ExecuteAsync(@"UPDATE dbo.Products SET CategoryId=@CategoryId,ProductName=@Name,Description=@Description,Price=@Price,ImageUrl=@Image,Unit=@Unit,IsVeg=@IsVeg,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE ProductId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            [SqlDataAccess.P("@Id", id), .. ProductParameters(restaurantId, userId, request, categoryId)]);

    public Task<int> SetProductAvailabilityAsync(int restaurantId, int userId, int id, bool isAvailable) =>
        sql.ExecuteAsync(@"UPDATE dbo.Products SET IsAvailable=@Available,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE ProductId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Available", isAvailable), SqlDataAccess.P("@UserId", userId),
            SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<int> ArchiveProductAsync(int restaurantId, int userId, int id) =>
        sql.ExecuteAsync(@"UPDATE dbo.Products SET IsDeleted=1,IsAvailable=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME()
WHERE ProductId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@UserId", userId), SqlDataAccess.P("@Id", id), SqlDataAccess.P("@RestaurantId", restaurantId));

    private static Microsoft.Data.SqlClient.SqlParameter[] ProductParameters(int restaurantId, int userId, CreateProductRequest request, int categoryId) =>
    [
        SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@CategoryId", categoryId),
        SqlDataAccess.P("@Name", request.Name.Trim()), SqlDataAccess.P("@Description", request.Description?.Trim()),
        SqlDataAccess.P("@Price", request.Price), SqlDataAccess.P("@Image", request.ImageUrl?.Trim()),
        SqlDataAccess.P("@Unit", request.Unit.Trim()), SqlDataAccess.P("@IsVeg", request.IsVeg),
        SqlDataAccess.P("@UserId", userId)
    ];
}
