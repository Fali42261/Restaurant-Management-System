using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize, Route("api/v1")]
public sealed class CatalogController(SqlDataAccess db) : ApiControllerBase(db)
{
    [HttpGet("categories")]
    public async Task<IActionResult> Categories() =>
        Success(await Db.QueryAsync(@"SELECT CategoryId, CategoryName AS Name, SortOrder, IsActive
FROM dbo.Categories
WHERE RestaurantId=@RestaurantId AND IsDeleted=0
ORDER BY SortOrder, CategoryName", P("@RestaurantId", CurrentRestaurantId)));

    [HttpPost("categories"), Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> CreateCategory(CategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120 || request.SortOrder < 0)
            return BadRequest(new { success=false, message="Category name is required (maximum 120 characters) and sort order cannot be negative." });
        var name=request.Name.Trim();
        var exists=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Categories WHERE RestaurantId=@RestaurantId AND CategoryName=@Name AND IsDeleted=0",
            P("@RestaurantId",CurrentRestaurantId),P("@Name",name));
        if(Convert.ToInt32(exists)>0) return Conflict(new {success=false,message="A category with this name already exists in this restaurant."});
        var id=Convert.ToInt32(await Db.ScalarAsync(@"INSERT dbo.Categories(RestaurantId,CategoryName,SortOrder,IsActive,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.CategoryId VALUES(@RestaurantId,@Name,@SortOrder,1,@UserId,SYSUTCDATETIME(),0)",
            P("@RestaurantId",CurrentRestaurantId),P("@Name",name),P("@SortOrder",request.SortOrder),P("@UserId",CurrentUserId)));
        return CreatedResult(new {categoryId=id,name});
    }

    [HttpPut("categories/{id:int}"), Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> UpdateCategory(int id,CategoryRequest request)
    {
        if(string.IsNullOrWhiteSpace(request.Name)||request.Name.Trim().Length>120||request.SortOrder<0)
            return BadRequest(new {success=false,message="Invalid category name or sort order."});
        var name=request.Name.Trim();
        var exists=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Categories WHERE RestaurantId=@RestaurantId AND CategoryName=@Name AND CategoryId<>@Id AND IsDeleted=0",
            P("@RestaurantId",CurrentRestaurantId),P("@Name",name),P("@Id",id));
        if(Convert.ToInt32(exists)>0) return Conflict(new {success=false,message="A category with this name already exists in this restaurant."});
        var n=await Db.ExecuteAsync(@"UPDATE dbo.Categories SET CategoryName=@Name,SortOrder=@SortOrder,IsActive=@Active,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE CategoryId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Name",name),P("@SortOrder",request.SortOrder),P("@Active",request.IsActive),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Category updated.");
    }

    [HttpDelete("categories/{id:int}"), Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var used=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Products WHERE RestaurantId=@RestaurantId AND CategoryId=@Id AND IsDeleted=0",
            P("@RestaurantId",CurrentRestaurantId),P("@Id",id));
        if(Convert.ToInt32(used)>0) return Conflict(new {success=false,message="Move or archive products in this category before deleting it."});
        var n=await Db.ExecuteAsync(@"UPDATE dbo.Categories SET IsDeleted=1,IsActive=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME()
WHERE CategoryId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Category archived.");
    }

    [HttpGet("products")]
    public async Task<IActionResult> Products([FromQuery]string? search,[FromQuery]int? categoryId,[FromQuery]int pageNumber=1,[FromQuery]int pageSize=25)
    {
        var page=Math.Max(1,pageNumber); var size=Math.Clamp(pageSize,1,100);
        var rows=await Db.QueryAsync(@"SELECT p.ProductId,p.CategoryId,c.CategoryName AS Category,p.ProductName AS Name,p.Description,p.Price,p.ImageUrl,p.Unit,p.IsAvailable,p.IsVeg
FROM dbo.Products p LEFT JOIN dbo.Categories c ON c.CategoryId=p.CategoryId AND c.RestaurantId=p.RestaurantId
WHERE p.RestaurantId=@RestaurantId AND p.IsDeleted=0
AND (@CategoryId IS NULL OR p.CategoryId=@CategoryId)
AND (@Search IS NULL OR p.ProductName LIKE '%'+@Search+'%' OR p.Description LIKE '%'+@Search+'%')
ORDER BY p.ProductName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            P("@RestaurantId",CurrentRestaurantId),P("@CategoryId",categoryId),P("@Search",string.IsNullOrWhiteSpace(search)?null:search.Trim()),
            P("@Offset",(page-1)*size),P("@PageSize",size+1));
        var hasMore=rows.Count>size;if(hasMore)rows.RemoveAt(size);
        return Success(new {items=rows,pageNumber=page,pageSize=size,hasMore});
    }

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> Product(int id)
    {
        var rows=await Db.QueryAsync(@"SELECT p.ProductId,p.CategoryId,c.CategoryName AS Category,p.ProductName AS Name,p.Description,p.Price,p.ImageUrl,p.Unit,p.IsAvailable,p.IsVeg
FROM dbo.Products p LEFT JOIN dbo.Categories c ON c.CategoryId=p.CategoryId AND c.RestaurantId=p.RestaurantId
WHERE p.ProductId=@Id AND p.RestaurantId=@RestaurantId AND p.IsDeleted=0",
            P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return rows.Count==0?NotFound():Success(rows[0]);
    }

    [HttpPost("products"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> CreateProduct(CreateProductRequest request)
    {
        var validation=await ValidateProduct(request);
        if(validation.Error is not null)return BadRequest(new {success=false,message=validation.Error});
        var duplicate=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Products WHERE RestaurantId=@RestaurantId AND ProductName=@Name AND IsDeleted=0",
            P("@RestaurantId",CurrentRestaurantId),P("@Name",request.Name.Trim()));
        if(Convert.ToInt32(duplicate)>0)return Conflict(new {success=false,message="A product with this name already exists in this restaurant."});
        var id=Convert.ToInt32(await Db.ScalarAsync(@"INSERT dbo.Products(RestaurantId,CategoryId,ProductName,Description,Price,ImageUrl,Unit,IsAvailable,IsVeg,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.ProductId VALUES(@RestaurantId,@CategoryId,@Name,@Description,@Price,@Image,@Unit,1,@IsVeg,@UserId,SYSUTCDATETIME(),0)",
            P("@RestaurantId",CurrentRestaurantId),P("@CategoryId",validation.CategoryId),P("@Name",request.Name.Trim()),
            P("@Description",request.Description?.Trim()),P("@Price",request.Price),P("@Image",request.ImageUrl?.Trim()),P("@Unit",request.Unit.Trim()),P("@IsVeg",request.IsVeg),P("@UserId",CurrentUserId)));
        return CreatedResult(new {productId=id});
    }

    [HttpPut("products/{id:int}"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> UpdateProduct(int id,CreateProductRequest request)
    {
        var validation=await ValidateProduct(request);
        if(validation.Error is not null)return BadRequest(new {success=false,message=validation.Error});
        var duplicate=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Products WHERE RestaurantId=@RestaurantId AND ProductName=@Name AND ProductId<>@Id AND IsDeleted=0",
            P("@RestaurantId",CurrentRestaurantId),P("@Name",request.Name.Trim()),P("@Id",id));
        if(Convert.ToInt32(duplicate)>0)return Conflict(new {success=false,message="A product with this name already exists in this restaurant."});
        var count=await Db.ExecuteAsync(@"UPDATE dbo.Products SET CategoryId=@CategoryId,ProductName=@Name,Description=@Description,Price=@Price,ImageUrl=@Image,Unit=@Unit,IsVeg=@IsVeg,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE ProductId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Id",id),P("@RestaurantId",CurrentRestaurantId),P("@CategoryId",validation.CategoryId),P("@Name",request.Name.Trim()),
            P("@Description",request.Description?.Trim()),P("@Price",request.Price),P("@Image",request.ImageUrl?.Trim()),P("@Unit",request.Unit.Trim()),P("@IsVeg",request.IsVeg),P("@UserId",CurrentUserId));
        return count==0?NotFound():Success(null,"Product updated.");
    }

    [HttpPut("products/{id:int}/availability"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> SetProductAvailability(int id,ProductAvailabilityRequest request)
    {
        var n=await Db.ExecuteAsync(@"UPDATE dbo.Products SET IsAvailable=@Available,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE ProductId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Available",request.IsAvailable),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Product availability updated.");
    }

    [HttpDelete("products/{id:int}"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var count=await Db.ExecuteAsync(@"UPDATE dbo.Products SET IsDeleted=1,IsAvailable=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME()
WHERE ProductId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return count==0?NotFound():Success(null,"Product archived.");
    }

    private async Task<(int? CategoryId,string? Error)> ValidateProduct(CreateProductRequest r)
    {
        if(string.IsNullOrWhiteSpace(r.Name)||r.Name.Trim().Length>160)return(null,"Product name is required and must be 160 characters or fewer.");
        if(r.Price<=0||r.Price>999999999999m)return(null,"Product price must be greater than zero and within the supported range.");
        if(r.Description?.Length>1000)return(null,"Product description cannot exceed 1000 characters.");
        if(string.IsNullOrWhiteSpace(r.Unit)||r.Unit.Trim().Length>40)return(null,"Product unit is required and must be 40 characters or fewer.");
        if(r.ImageUrl?.Length>1000||(!string.IsNullOrWhiteSpace(r.ImageUrl)&&(!Uri.TryCreate(r.ImageUrl,UriKind.Absolute,out var uri)||(uri.Scheme!="https"&&uri.Scheme!="http"))))
            return(null,"Image URL must be a valid HTTP or HTTPS URL.");
        if(string.IsNullOrWhiteSpace(r.Category))return(null,"Select a category.");
        var rows=await Db.QueryAsync("SELECT TOP(1) CategoryId FROM dbo.Categories WHERE RestaurantId=@RestaurantId AND CategoryName=@Name AND IsActive=1 AND IsDeleted=0",
            P("@RestaurantId",CurrentRestaurantId),P("@Name",r.Category.Trim()));
        return rows.Count==0?(null,"Selected category does not exist or is inactive."):(Convert.ToInt32(rows[0]["CategoryId"]),null);
    }
}
public sealed record CategoryRequest(string Name,int SortOrder=0,bool IsActive=true);
public sealed record ProductAvailabilityRequest(bool IsAvailable);
