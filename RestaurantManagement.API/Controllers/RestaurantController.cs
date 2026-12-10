using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize, Route("api/v1")]
public sealed class RestaurantController(SqlDataAccess db) : ApiControllerBase(db)
{
    [HttpGet("floors")]
    public async Task<IActionResult> Floors() =>
        Success(await Db.QueryAsync(@"SELECT FloorId,FloorName AS Name,IsActive FROM dbo.Floors
WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1 ORDER BY SortOrder,FloorName",
            P("@RestaurantId",CurrentRestaurantId)));

    [HttpPost("floors"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> AddFloor(CreateFloorRequest r)
    {
        if(string.IsNullOrWhiteSpace(r.Name)||r.Name.Trim().Length>100)return BadRequest(new {success=false,message="Floor name is required and must be 100 characters or fewer."});
        var name=r.Name.Trim();
        var exists=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Floors WHERE RestaurantId=@RestaurantId AND FloorName=@Name AND IsDeleted=0",P("@RestaurantId",CurrentRestaurantId),P("@Name",name));
        if(Convert.ToInt32(exists)>0)return Conflict(new {success=false,message="A floor with this name already exists."});
        var id=Convert.ToInt32(await Db.ScalarAsync(@"INSERT dbo.Floors(RestaurantId,FloorName,SortOrder,IsActive,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.FloorId VALUES(@RestaurantId,@Name,0,1,@UserId,SYSUTCDATETIME(),0)",P("@RestaurantId",CurrentRestaurantId),P("@Name",name),P("@UserId",CurrentUserId)));
        return CreatedResult(new {floorId=id});
    }

    [HttpPut("floors/{id:int}"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> UpdateFloor(int id,UpdateFloorRequest r)
    {
        if(string.IsNullOrWhiteSpace(r.Name)||r.Name.Trim().Length>100)return BadRequest(new {success=false,message="Invalid floor name."});
        var name=r.Name.Trim();
        var exists=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Floors WHERE RestaurantId=@RestaurantId AND FloorName=@Name AND FloorId<>@Id AND IsDeleted=0",P("@RestaurantId",CurrentRestaurantId),P("@Name",name),P("@Id",id));
        if(Convert.ToInt32(exists)>0)return Conflict(new {success=false,message="A floor with this name already exists."});
        var n=await Db.ExecuteAsync("UPDATE dbo.Floors SET FloorName=@Name,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE FloorId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Name",name),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Floor updated.");
    }

    [HttpDelete("floors/{id:int}"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> DeleteFloor(int id)
    {
        var remaining=Convert.ToInt32(await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Floors WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1",P("@RestaurantId",CurrentRestaurantId)));
        if(remaining<=1)return Conflict(new {success=false,message="At least one active floor must remain in the restaurant."});
        var used=Convert.ToInt32(await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantId=@RestaurantId AND FloorId=@Id AND IsDeleted=0",P("@RestaurantId",CurrentRestaurantId),P("@Id",id)));
        if(used>0)return Conflict(new {success=false,message="Move or delete the floor tables first."});
        var n=await Db.ExecuteAsync("UPDATE dbo.Floors SET IsDeleted=1,IsActive=0,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME() WHERE FloorId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Floor deleted.");
    }

    [HttpGet("tables")]
    public async Task<IActionResult> Tables() =>
        Success(await Db.QueryAsync(@"SELECT t.RestaurantTableId AS TableId,t.TableName AS Name,t.Capacity AS Seats,t.TableStatus AS Status,
t.FloorId,f.FloorName AS FloorName FROM dbo.RestaurantTables t INNER JOIN dbo.Floors f ON f.FloorId=t.FloorId AND f.RestaurantId=t.RestaurantId
WHERE t.RestaurantId=@RestaurantId AND t.IsDeleted=0 ORDER BY f.SortOrder,f.FloorName,t.TableName",P("@RestaurantId",CurrentRestaurantId)));

    [HttpPost("tables"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> AddTable(CreateTableRequest r)
    {
        if(string.IsNullOrWhiteSpace(r.Name)||r.Name.Trim().Length>50||r.Seats<1||r.Seats>100)return BadRequest(new {success=false,message="Table name is required and seats must be between 1 and 100."});
        var floor=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Floors WHERE FloorId=@Floor AND RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1",P("@Floor",r.FloorId),P("@RestaurantId",CurrentRestaurantId));
        if(Convert.ToInt32(floor)==0)return BadRequest(new {success=false,message="Selected floor does not exist in this restaurant."});
        var duplicate=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantId=@RestaurantId AND TableName=@Name AND IsDeleted=0",P("@RestaurantId",CurrentRestaurantId),P("@Name",r.Name.Trim()));
        if(Convert.ToInt32(duplicate)>0)return Conflict(new {success=false,message="A table with this name already exists in this restaurant."});
        var id=Convert.ToInt32(await Db.ScalarAsync(@"INSERT dbo.RestaurantTables(RestaurantId,FloorId,TableName,Capacity,TableStatus,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.RestaurantTableId VALUES(@RestaurantId,@Floor,@Name,@Seats,'Available',@UserId,SYSUTCDATETIME(),0)",
            P("@RestaurantId",CurrentRestaurantId),P("@Floor",r.FloorId),P("@Name",r.Name.Trim()),P("@Seats",r.Seats),P("@UserId",CurrentUserId)));
        return CreatedResult(new {tableId=id});
    }

    [HttpPut("tables/{id:int}"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> UpdateTable(int id,UpdateTableRequest r)
    {
        if(string.IsNullOrWhiteSpace(r.Name)||r.Name.Trim().Length>50||r.Seats<1||r.Seats>100)return BadRequest(new {success=false,message="Invalid table name or seats."});
        var floor=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Floors WHERE FloorId=@Floor AND RestaurantId=@RestaurantId AND IsDeleted=0 AND IsActive=1",P("@Floor",r.FloorId),P("@RestaurantId",CurrentRestaurantId));
        if(Convert.ToInt32(floor)==0)return BadRequest(new {success=false,message="Selected floor does not exist in this restaurant."});
        var duplicate=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantId=@RestaurantId AND TableName=@Name AND RestaurantTableId<>@Id AND IsDeleted=0",P("@RestaurantId",CurrentRestaurantId),P("@Name",r.Name.Trim()),P("@Id",id));
        if(Convert.ToInt32(duplicate)>0)return Conflict(new {success=false,message="A table with this name already exists."});
        var n=await Db.ExecuteAsync(@"UPDATE dbo.RestaurantTables SET TableName=@Name,Capacity=@Seats,FloorId=@Floor,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Name",r.Name.Trim()),P("@Seats",r.Seats),P("@Floor",r.FloorId),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Table updated.");
    }

    [HttpDelete("tables/{id:int}"),Authorize(Roles="Owner,Manager")]
    public async Task<IActionResult> DeleteTable(int id)
    {
        var inUse=await Db.ScalarAsync(@"SELECT
(SELECT COUNT(1) FROM dbo.Orders WHERE RestaurantId=@RestaurantId AND RestaurantTableId=@Id AND IsDeleted=0 AND OrderStatus NOT IN('Completed','Cancelled'))+
(SELECT COUNT(1) FROM dbo.Reservations WHERE RestaurantId=@RestaurantId AND RestaurantTableId=@Id AND IsDeleted=0 AND ReservationStatus IN('Pending','Confirmed'))",
            P("@RestaurantId",CurrentRestaurantId),P("@Id",id));
        if(Convert.ToInt32(inUse)>0)return Conflict(new {success=false,message="Table is linked to an active order or reservation."});
        var n=await Db.ExecuteAsync("UPDATE dbo.RestaurantTables SET IsDeleted=1,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME() WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Table deleted.");
    }

    [HttpPut("tables/{id:int}/status")]
    public async Task<IActionResult> TableStatus(int id,UpdateStatusRequest r)
    {
        var allowed=new[]{"Available","Occupied","Reserved","Cleaning","OutOfService","Order Placed","Preparing","Ready","Served","Dining","Bill Pending"};
        if(!allowed.Contains(r.Status,StringComparer.OrdinalIgnoreCase))return BadRequest(new {success=false,message="Invalid table status."});
        var status=allowed.First(x=>x.Equals(r.Status,StringComparison.OrdinalIgnoreCase));
        var n=await Db.ExecuteAsync("UPDATE dbo.RestaurantTables SET TableStatus=@Status,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Status",status),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Table status updated.");
    }

    [HttpGet("orders/{id:int}")]
    public async Task<IActionResult> Order(int id)
    {
        var rows=await Db.QueryAsync(@"SELECT o.OrderId,o.OrderNumber,o.CustomerName,o.OrderType,o.RestaurantTableId AS TableId,
o.Subtotal,o.DiscountAmount AS Discount,o.TaxAmount AS Tax,o.TotalAmount AS Total,o.PaymentStatus AS PaymentMethod,
o.OrderStatus AS Status,o.CreatedDate AS CreatedAt
FROM dbo.Orders o WHERE o.OrderId=@Id AND o.RestaurantId=@RestaurantId AND o.IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        if(rows.Count==0)return NotFound();
        var items=await Db.QueryAsync(@"SELECT oi.OrderItemId,oi.ProductId,oi.ProductName,oi.Quantity,oi.UnitPrice,oi.Notes
FROM dbo.OrderItems oi WHERE oi.OrderId=@Id AND oi.RestaurantId=@RestaurantId AND oi.IsDeleted=0 ORDER BY oi.OrderItemId",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return Success(new {order=rows[0],items});
    }

    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery]string? status,[FromQuery]int pageNumber=1,[FromQuery]int pageSize=100)
    {
        var page=Math.Max(1,pageNumber);var size=Math.Clamp(pageSize,1,100);
        var rows=await Db.QueryAsync(@"SELECT o.OrderId,o.OrderNumber,o.CustomerName,o.OrderType,o.RestaurantTableId AS TableId,
o.TotalAmount AS Total,o.OrderStatus AS Status,o.CreatedDate AS CreatedAt,
COUNT(oi.OrderItemId) AS Quantity,
STRING_AGG(CONCAT(oi.ProductName,' × ',CONVERT(VARCHAR(20),oi.Quantity)),', ') AS ItemSummary
FROM dbo.Orders o LEFT JOIN dbo.OrderItems oi ON oi.OrderId=o.OrderId AND oi.RestaurantId=o.RestaurantId AND oi.IsDeleted=0
WHERE o.RestaurantId=@RestaurantId AND o.IsDeleted=0 AND (@Status IS NULL OR o.OrderStatus=@Status)
GROUP BY o.OrderId,o.OrderNumber,o.CustomerName,o.OrderType,o.RestaurantTableId,o.TotalAmount,o.OrderStatus,o.CreatedDate
ORDER BY o.CreatedDate DESC OFFSET @Offset ROWS FETCH NEXT @Take ROWS ONLY",
            P("@RestaurantId",CurrentRestaurantId),P("@Status",string.IsNullOrWhiteSpace(status)?null:status.Trim()),P("@Offset",(page-1)*size),P("@Take",size+1));
        var hasMore=rows.Count>size;if(hasMore)rows.RemoveAt(size);
        return Success(new {items=rows,pageNumber=page,pageSize=size,hasMore});
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest r)
    {
        if(r.Items is null||r.Items.Count is <1 or >100||r.Items.Any(x=>x.ProductId<=0||x.Quantity is <1 or >1000||x.Notes?.Length>500))
            return BadRequest(new {success=false,message="An order must contain 1 to 100 valid product lines."});
        var orderType=(r.OrderType??"").Replace(" ","").Replace("-","").ToLowerInvariant();
        if(orderType is not ("dinein" or "takeaway" or "delivery"))return BadRequest(new {success=false,message="Invalid order type."});
        if(r.CustomerName?.Length>150||r.Discount<0||r.Tax<0)return BadRequest(new {success=false,message="Customer name, discount or tax is invalid."});
        if(orderType=="dinein"&&!r.TableId.HasValue)return BadRequest(new {success=false,message="A table must be selected for dine-in orders."});
        if(r.TableId.HasValue)
        {
            var table=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
                P("@Id",r.TableId.Value),P("@RestaurantId",CurrentRestaurantId));
            if(Convert.ToInt32(table)==0)return BadRequest(new {success=false,message="Selected table does not belong to this restaurant."});
        }
        var ids=r.Items.Select(x=>x.ProductId).Distinct().ToArray();
        var parameters=ids.Select((id,index)=>P("@P"+index,id)).Append(P("@RestaurantId",CurrentRestaurantId)).ToArray();
        var products=await Db.QueryAsync("SELECT ProductId,ProductName,Price FROM dbo.Products WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsAvailable=1 AND ProductId IN ("+string.Join(",",ids.Select((_,i)=>"@P"+i))+")",parameters);
        if(products.Count!=ids.Length)return BadRequest(new {success=false,message="One or more products are unavailable or belong to another restaurant."});
        var byId=products.ToDictionary(x=>Convert.ToInt32(x["ProductId"]),x=>x);
        var subtotal=r.Items.Sum(x=>Convert.ToDecimal(byId[x.ProductId]["Price"])*x.Quantity);
        if(r.Discount>subtotal)return BadRequest(new {success=false,message="Discount cannot exceed subtotal."});
        var total=subtotal-r.Discount+r.Tax;if(total<=0)return BadRequest(new {success=false,message="Order total must be greater than zero."});
        var json=System.Text.Json.JsonSerializer.Serialize(r.Items.Select(x=>new {x.ProductId,ProductName=byId[x.ProductId]["ProductName"]?.ToString(),x.Quantity,UnitPrice=Convert.ToDecimal(byId[x.ProductId]["Price"]),LineTotal=Convert.ToDecimal(byId[x.ProductId]["Price"])*x.Quantity,x.Notes}));
        var number="ORD-"+Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        var rows=await Db.QueryAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT dbo.Orders(RestaurantId,OrderNumber,OrderType,RestaurantTableId,CustomerName,Subtotal,DiscountAmount,TaxAmount,TotalAmount,OrderStatus,PaymentStatus,CreatedBy,CreatedDate,IsDeleted)
VALUES(@RestaurantId,@Number,@Type,@Table,@Customer,@Subtotal,@Discount,@Tax,@Total,'Placed','Pending',@UserId,SYSUTCDATETIME(),0);
DECLARE @OrderId INT=CONVERT(INT,SCOPE_IDENTITY());
INSERT dbo.OrderItems(RestaurantId,OrderId,ProductId,ProductName,Quantity,UnitPrice,DiscountAmount,LineTotal,Notes,CreatedBy,CreatedDate,IsDeleted)
SELECT @RestaurantId,@OrderId,j.ProductId,j.ProductName,j.Quantity,j.UnitPrice,0,j.LineTotal,j.Notes,@UserId,SYSUTCDATETIME(),0
FROM OPENJSON(@ItemsJson) WITH(ProductId INT '$.ProductId',ProductName NVARCHAR(160) '$.ProductName',Quantity DECIMAL(18,3) '$.Quantity',UnitPrice DECIMAL(18,2) '$.UnitPrice',LineTotal DECIMAL(18,2) '$.LineTotal',Notes NVARCHAR(500) '$.Notes') j;
INSERT dbo.KitchenTickets(RestaurantId,OrderId,TicketNumber,TicketStatus,CreatedBy,CreatedDate,IsDeleted)
VALUES(@RestaurantId,@OrderId,'KOT-'+@Number,'New',@UserId,SYSUTCDATETIME(),0);
IF @Table IS NOT NULL UPDATE dbo.RestaurantTables SET TableStatus='Order Placed',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RestaurantTableId=@Table AND RestaurantId=@RestaurantId;
COMMIT TRANSACTION;
SELECT @OrderId AS OrderId,@Number AS OrderNumber,'Pending' AS PaymentStatus,'New' AS KotStatus;",
            P("@RestaurantId",CurrentRestaurantId),P("@Number",number),P("@Type",orderType=="dinein"?"DineIn":orderType=="takeaway"?"Takeaway":"Delivery"),
            P("@Table",r.TableId),P("@Customer",r.CustomerName?.Trim()),P("@Subtotal",subtotal),P("@Discount",r.Discount),P("@Tax",r.Tax),P("@Total",total),
            P("@UserId",CurrentUserId),P("@ItemsJson",json));
        return rows.Count==0?StatusCode(500,new {success=false,message="Order was not saved."}):CreatedResult(rows[0]);
    }

    [HttpPost("orders/{id:int}/bill")]
    [Authorize(Roles="Owner,Manager,Staff")]
    public async Task<IActionResult> CreateOrderBill(int id)
    {
        var rows=await Db.QueryAsync(@"SELECT OrderId,Subtotal,DiscountAmount,TaxAmount,TotalAmount FROM dbo.Orders
WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        if(rows.Count==0)return NotFound();
        var existing=await Db.QueryAsync("SELECT BillId,InvoiceNumber,BillStatus AS Status FROM dbo.Bills WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        if(existing.Count>0)return Conflict(new {success=false,message="An invoice has already been generated for this order.",billId=existing[0]["BillId"],invoiceNumber=existing[0]["InvoiceNumber"],status=existing[0]["Status"]});
        var order=rows[0];var invoice="INV-"+Guid.NewGuid().ToString("N").ToUpperInvariant();
        var billId=Convert.ToInt32(await Db.ScalarAsync(@"INSERT dbo.Bills(RestaurantId,OrderId,InvoiceNumber,Subtotal,DiscountAmount,TaxAmount,TotalAmount,AmountPaid,BillStatus,CreatedBy,CreatedDate,IsDeleted)
OUTPUT INSERTED.BillId VALUES(@RestaurantId,@OrderId,@Invoice,@Subtotal,@Discount,@Tax,@Total,0,'Unpaid',@UserId,SYSUTCDATETIME(),0)",
            P("@RestaurantId",CurrentRestaurantId),P("@OrderId",id),P("@Invoice",invoice),P("@Subtotal",order["Subtotal"]),P("@Discount",order["DiscountAmount"]),
            P("@Tax",order["TaxAmount"]),P("@Total",order["TotalAmount"]),P("@UserId",CurrentUserId)));
        return CreatedResult(new {billId,invoiceNumber=invoice,status="Unpaid",total=order["TotalAmount"]},"Unpaid invoice generated.");
    }

    [HttpPut("orders/{id:int}/items"),Authorize(Roles="Owner,Manager,Staff")]
    public async Task<IActionResult> ReplaceOrderItems(int id,ReplaceOrderItemsRequest request)
    {
        if(request.Items is null||request.Items.Count is <1 or >100||request.Items.Any(x=>x.ProductId<=0||x.Quantity is <1 or >1000))
            return BadRequest(new {success=false,message="An order must contain 1 to 100 valid product lines."});
        var orders=await Db.QueryAsync("SELECT DiscountAmount,TaxAmount,OrderStatus FROM dbo.Orders WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        if(orders.Count==0)return NotFound();
        if(orders[0]["OrderStatus"]?.ToString() is "Completed" or "Cancelled")return Conflict(new {success=false,message="Completed or cancelled orders cannot be edited."});
        var paid=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Bills WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND AmountPaid>0 AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        if(Convert.ToInt32(paid)>0)return Conflict(new {success=false,message="An order with payment received cannot be edited."});
        var ids=request.Items.Select(x=>x.ProductId).Distinct().ToArray();
        var pars=ids.Select((v,i)=>P("@P"+i,v)).Append(P("@RestaurantId",CurrentRestaurantId)).ToArray();
        var products=await Db.QueryAsync("SELECT ProductId,ProductName,Price FROM dbo.Products WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsAvailable=1 AND ProductId IN ("+string.Join(",",ids.Select((_,i)=>"@P"+i))+")",pars);
        if(products.Count!=ids.Length)return BadRequest(new {success=false,message="One or more products are unavailable."});
        var byId=products.ToDictionary(x=>Convert.ToInt32(x["ProductId"]),x=>x);
        var subtotal=request.Items.Sum(x=>Convert.ToDecimal(byId[x.ProductId]["Price"])*x.Quantity);
        var discount=Convert.ToDecimal(orders[0]["DiscountAmount"]);var tax=Convert.ToDecimal(orders[0]["TaxAmount"]);var total=subtotal-discount+tax;
        if(total<=0||discount>subtotal)return BadRequest(new {success=false,message="Updated order total is invalid."});
        var json=System.Text.Json.JsonSerializer.Serialize(request.Items.Select(x=>new {x.ProductId,ProductName=byId[x.ProductId]["ProductName"]?.ToString(),x.Quantity,UnitPrice=Convert.ToDecimal(byId[x.ProductId]["Price"]),LineTotal=Convert.ToDecimal(byId[x.ProductId]["Price"])*x.Quantity,x.Notes}));
        await Db.ExecuteAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.OrderItems SET IsDeleted=1,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME(),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0;
INSERT dbo.OrderItems(RestaurantId,OrderId,ProductId,ProductName,Quantity,UnitPrice,DiscountAmount,LineTotal,Notes,CreatedBy,CreatedDate,IsDeleted)
SELECT @RestaurantId,@Id,j.ProductId,j.ProductName,j.Quantity,j.UnitPrice,0,j.LineTotal,j.Notes,@UserId,SYSUTCDATETIME(),0
FROM OPENJSON(@ItemsJson) WITH(ProductId INT '$.ProductId',ProductName NVARCHAR(160) '$.ProductName',Quantity DECIMAL(18,3) '$.Quantity',UnitPrice DECIMAL(18,2) '$.UnitPrice',LineTotal DECIMAL(18,2) '$.LineTotal',Notes NVARCHAR(500) '$.Notes') j;
UPDATE dbo.Orders SET Subtotal=@Subtotal,TotalAmount=@Total,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE OrderId=@Id AND RestaurantId=@RestaurantId;
UPDATE dbo.Bills SET Subtotal=@Subtotal,TotalAmount=@Total,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND BillStatus='Unpaid' AND IsDeleted=0;
COMMIT TRANSACTION;",P("@Id",id),P("@RestaurantId",CurrentRestaurantId),P("@UserId",CurrentUserId),P("@ItemsJson",json),P("@Subtotal",subtotal),P("@Total",total));
        return Success(new {orderId=id,subtotal,discount,tax,total},"Order items updated.");
    }

    [HttpPut("orders/{id:int}")]
    public async Task<IActionResult> UpdateOrder(int id,UpdateOrderRequest r)
    {
        var types=new[]{"DineIn","Dine-In","Takeaway","Take Away","Delivery"};
        var statuses=new[]{"Placed","Preparing","Ready","Completed","Cancelled"};
        if(!types.Contains(r.OrderType,StringComparer.OrdinalIgnoreCase)||!statuses.Contains(r.Status,StringComparer.OrdinalIgnoreCase))
            return BadRequest(new {success=false,message="Invalid order type or status."});
        if(r.CustomerName?.Length>150)return BadRequest(new {success=false,message="Customer name cannot exceed 150 characters."});
        if(r.TableId.HasValue)
        {
            var table=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Id",r.TableId.Value),P("@RestaurantId",CurrentRestaurantId));
            if(Convert.ToInt32(table)==0)return BadRequest(new {success=false,message="Selected table does not belong to this restaurant."});
        }
        var n=await Db.ExecuteAsync(@"UPDATE dbo.Orders SET CustomerName=@Customer,OrderType=@Type,RestaurantTableId=@Table,OrderStatus=@Status,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Customer",r.CustomerName?.Trim()),P("@Type",r.OrderType),P("@Table",r.TableId),P("@Status",r.Status),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Order updated.");
    }

    [HttpDelete("orders/{id:int}")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var order=await Db.QueryAsync("SELECT OrderStatus FROM dbo.Orders WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        if(order.Count==0)return NotFound();
        var paid=Convert.ToInt32(await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.Bills WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND AmountPaid>0 AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId)));
        if(paid>0)return Conflict(new {success=false,message="An order with payment received cannot be deleted."});
        await Db.ExecuteAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.Bills SET BillStatus='Cancelled',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND AmountPaid=0 AND BillStatus='Unpaid' AND IsDeleted=0;
UPDATE dbo.KitchenTickets SET TicketStatus='Cancelled',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND TicketStatus IN('New','Preparing','Ready') AND IsDeleted=0;
UPDATE dbo.Orders SET IsDeleted=1,OrderStatus='Cancelled',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0;
IF EXISTS(SELECT 1 FROM dbo.Orders WHERE OrderId=@Id AND RestaurantTableId IS NOT NULL)
 UPDATE t SET TableStatus='Available',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
 FROM dbo.RestaurantTables t INNER JOIN dbo.Orders o ON o.RestaurantTableId=t.RestaurantTableId WHERE o.OrderId=@Id AND t.RestaurantId=@RestaurantId;
COMMIT TRANSACTION;",P("@Id",id),P("@RestaurantId",CurrentRestaurantId),P("@UserId",CurrentUserId));
        return Success(null,"Order cancelled and unpaid invoice cancelled.");
    }

    [HttpPut("orders/{id:int}/status")]
    public async Task<IActionResult> OrderStatus(int id,UpdateStatusRequest r)
    {
        var allowed=new[]{"Placed","Preparing","Ready","Completed","Cancelled"};
        if(!allowed.Contains(r.Status,StringComparer.OrdinalIgnoreCase))return BadRequest(new {success=false,message="Invalid order status."});
        var status=allowed.First(x=>x.Equals(r.Status,StringComparison.OrdinalIgnoreCase));
        var n=await Db.ExecuteAsync("UPDATE dbo.Orders SET OrderStatus=@Status,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Status",status),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return n==0?NotFound():Success(null,"Order status updated.");
    }

    [HttpGet("reservations/{id:int}")]
    public async Task<IActionResult> Reservation(int id)
    {
        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Reservations_GetById",
            P("@ReservationId", id),
            P("@RestaurantId", CurrentRestaurantId));
        return rows.Count == 0 ? NotFound() : Success(rows[0]);
    }

    [HttpGet("reservations")]
    public async Task<IActionResult> Reservations(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] DateTime? date = null,
        [FromQuery] string? status = null)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Reservations_List",
            P("@RestaurantId", CurrentRestaurantId),
            P("@PageNumber", page),
            P("@PageSize", size),
            P("@ReservationDate", date?.Date),
            P("@Status", string.IsNullOrWhiteSpace(status) ? null : status.Trim()));

        return Success(new { items = rows, pageNumber = page, pageSize = size });
    }

    [HttpPost("reservations")]
    public async Task<IActionResult> AddReservation(CreateReservationRequest r)
    {
        if (!ValidReservationMobile(r.MobileNumber) ||
            string.IsNullOrWhiteSpace(r.GuestName) || r.GuestName.Trim().Length > 150 ||
            r.GuestCount < 1 || r.GuestCount > 100 ||
            r.Notes?.Length > 1000 ||
            r.ReservationDate.Date < DateTime.Today ||
            r.ReservationDate.Date > DateTime.Today.AddYears(1) ||
            r.ReservationTime < TimeSpan.Zero || r.ReservationTime >= TimeSpan.FromDays(1))
            return BadRequest(new { success = false, message = "Enter valid guest details, guest count and a reservation date/time within the next year." });

        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Reservations_Create",
            P("@RestaurantId", CurrentRestaurantId),
            P("@RestaurantTableId", r.TableId),
            P("@GuestName", r.GuestName.Trim()),
            P("@MobileNumber", r.MobileNumber.Trim()),
            P("@ReservationDate", r.ReservationDate.Date),
            P("@ReservationTime", r.ReservationTime),
            P("@GuestCount", r.GuestCount),
            P("@SpecialRequest", r.Notes?.Trim()),
            P("@UserId", CurrentUserId));

        if (rows.Count == 0 || !rows[0].TryGetValue("ReservationId", out var reservationId))
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { success = false, message = "Reservation was not created. Please try again." });

        return CreatedResult(new { reservationId = Convert.ToInt32(reservationId) });
    }

    [HttpPut("reservations/{id:int}")]
    public async Task<IActionResult> UpdateReservation(int id, CreateReservationRequest r)
    {
        if (!ValidReservationMobile(r.MobileNumber) ||
            string.IsNullOrWhiteSpace(r.GuestName) || r.GuestName.Trim().Length > 150 ||
            r.GuestCount < 1 || r.GuestCount > 100 || r.Notes?.Length > 1000 ||
            r.ReservationDate.Date < DateTime.Today ||
            r.ReservationDate.Date > DateTime.Today.AddYears(1) ||
            r.ReservationTime < TimeSpan.Zero || r.ReservationTime >= TimeSpan.FromDays(1))
            return BadRequest(new { success = false, message = "Invalid guest details, guest count or reservation date/time." });

        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Reservations_Update",
            P("@ReservationId", id),
            P("@RestaurantId", CurrentRestaurantId),
            P("@RestaurantTableId", r.TableId),
            P("@GuestName", r.GuestName.Trim()),
            P("@MobileNumber", r.MobileNumber.Trim()),
            P("@ReservationDate", r.ReservationDate.Date),
            P("@ReservationTime", r.ReservationTime),
            P("@GuestCount", r.GuestCount),
            P("@SpecialRequest", r.Notes?.Trim()),
            P("@UserId", CurrentUserId));

        return rows.Count == 0 ? NotFound() : Success(null, "Reservation updated.");
    }

    [HttpPut("reservations/{id:int}/status")]
    public async Task<IActionResult> ReservationStatus(int id, UpdateStatusRequest r)
    {
        var allowed = new[] { "Pending", "Confirmed", "Cancelled", "Seated", "Completed", "NoShow" };
        if (!allowed.Contains(r.Status, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Invalid reservation status." });

        var status = allowed.First(x => x.Equals(r.Status, StringComparison.OrdinalIgnoreCase));
        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Reservations_UpdateStatus",
            P("@ReservationId", id),
            P("@RestaurantId", CurrentRestaurantId),
            P("@Status", status),
            P("@UserId", CurrentUserId));

        var affected = rows.Count == 0 ? 0 : Convert.ToInt32(rows[0]["AffectedRows"]);
        return affected == 0 ? NotFound() : Success(null, "Reservation status updated.");
    }

    private static bool ValidReservationMobile(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim();
        if (normalized.StartsWith("+", StringComparison.Ordinal)) normalized = normalized[1..];
        return normalized.Length is >= 10 and <= 15 && normalized.All(char.IsDigit);
    }

    [HttpDelete("reservations/{id:int}"), Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> DeleteReservation(int id)
    {
        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Reservations_Delete",
            P("@ReservationId", id),
            P("@RestaurantId", CurrentRestaurantId),
            P("@UserId", CurrentUserId));

        var affected = rows.Count == 0 ? 0 : Convert.ToInt32(rows[0]["AffectedRows"]);
        return affected == 0 ? NotFound() : Success(null, "Reservation deleted.");
    }

    [HttpGet("kots/{id:int}")]
    public async Task<IActionResult> Kot(int id)
    {
        var rows = await Db.QueryAsync(@"SELECT kt.KitchenTicketId AS TicketId, kt.OrderId, kt.TicketNumber,
    o.OrderNumber, o.OrderType, o.RestaurantTableId AS TableId,
    kt.TicketStatus AS Status, kt.CreatedDate AS CreatedAt, kt.UpdatedDate AS UpdatedAt
FROM dbo.KitchenTickets AS kt
INNER JOIN dbo.Orders AS o ON o.OrderId = kt.OrderId AND o.RestaurantId = kt.RestaurantId
WHERE kt.KitchenTicketId = @Id AND kt.RestaurantId = TRY_CONVERT(INT, SESSION_CONTEXT(N'RestaurantId'))
  AND kt.IsDeleted = 0 AND o.IsDeleted = 0", P("@Id", id));
        if (rows.Count == 0) return NotFound();
        var items = await Db.QueryAsync(@"SELECT oi.ProductId, oi.ProductName, oi.Quantity, oi.Notes
FROM dbo.OrderItems AS oi
INNER JOIN dbo.KitchenTickets AS kt ON kt.OrderId = oi.OrderId AND kt.RestaurantId = oi.RestaurantId
WHERE kt.KitchenTicketId = @Id AND kt.RestaurantId = TRY_CONVERT(INT, SESSION_CONTEXT(N'RestaurantId'))
  AND kt.IsDeleted = 0 AND oi.IsDeleted = 0
ORDER BY oi.OrderItemId", P("@Id", id));
        return Success(new { ticket = rows[0], items });
    }

    [HttpGet("kots")]
    public async Task<IActionResult> Kots([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25, [FromQuery] string? status = null)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await Db.QueryProcedureAsync("dbo.usp_KitchenTickets_ListPaged", P("@PageNumber", page), P("@PageSize", size + 1), P("@Status", status));
        var hasMore = rows.Count > size;
        if (hasMore) rows.RemoveAt(size);
        return Success(new { items = rows, pageNumber = page, pageSize = size, hasMore });
    }

    [HttpPut("kots/{id:int}/status")]
    public async Task<IActionResult> KotStatus(int id, UpdateStatusRequest r)
    {
        var allowed = new[] { "Preparing", "Ready", "Served", "Cancelled" };
        if (!allowed.Contains(r.Status, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Invalid kitchen ticket status." });

        var status = allowed.First(x => x.Equals(r.Status, StringComparison.OrdinalIgnoreCase));
        var rows = await Db.QueryProcedureAsync("dbo.usp_KitchenTicket_UpdateStatus", P("@TicketId", id), P("@Status", status));
        if (rows.Count == 0) return NotFound();
        var outcome = rows[0]["Outcome"]?.ToString();
        if (outcome == "NotFound") return NotFound();
        if (outcome == "InvalidTransition")
            return Conflict(new { success = false, message = "Kitchen ticket status transition is not allowed." });
        if (outcome != "Updated")
            return Conflict(new { success = false, message = "Kitchen ticket was changed by another request. Refresh and try again." });

        var tableStatus = status switch
        {
            "Preparing" => "Preparing",
            "Ready" => "Ready",
            "Served" => "Served",
            "Cancelled" => "Available",
            _ => null
        };
        var orderStatus = status switch
        {
            "Preparing" => "Preparing",
            "Ready" => "Ready",
            "Served" => "Served",
            "Cancelled" => "Cancelled",
            _ => null
        };
        if (orderStatus is not null)
        {
            await Db.ExecuteAsync(@"UPDATE o
SET o.OrderStatus=CASE
    WHEN @Status=N'Served' AND EXISTS
    (
        SELECT 1 FROM dbo.Bills b
        WHERE b.OrderId=o.OrderId AND b.RestaurantId=o.RestaurantId
          AND b.IsDeleted=0 AND b.BillStatus=N'Paid'
          AND b.AmountPaid>=b.TotalAmount
    ) THEN N'Completed'
    ELSE @Status
END,
o.UpdatedBy=@UserId,o.UpdatedDate=SYSUTCDATETIME()
FROM dbo.Orders o
INNER JOIN dbo.KitchenTickets kt ON kt.OrderId=o.OrderId AND kt.RestaurantId=o.RestaurantId
WHERE kt.KitchenTicketId=@TicketId AND kt.RestaurantId=@RestaurantId AND kt.IsDeleted=0 AND o.IsDeleted=0",
                P("@Status",orderStatus),P("@UserId",CurrentUserId),P("@TicketId",id),P("@RestaurantId",CurrentRestaurantId));
        }
        if (tableStatus is not null)
        {
            await Db.ExecuteAsync(@"UPDATE t
SET t.TableStatus = CASE
    WHEN @Status=N'Served' AND EXISTS
    (
        SELECT 1 FROM dbo.Bills b
        WHERE b.OrderId=o.OrderId AND b.RestaurantId=o.RestaurantId
          AND b.IsDeleted=0 AND b.BillStatus=N'Paid'
          AND b.AmountPaid>=b.TotalAmount
    ) THEN N'Available'
    ELSE @Status
END,
t.UpdatedBy=@UserId, t.UpdatedDate = SYSUTCDATETIME()
FROM dbo.RestaurantTables AS t
INNER JOIN dbo.Orders AS o ON o.RestaurantTableId = t.RestaurantTableId AND o.RestaurantId = t.RestaurantId AND o.IsDeleted = 0
INNER JOIN dbo.KitchenTickets AS kt ON kt.OrderId = o.OrderId AND kt.RestaurantId = o.RestaurantId
WHERE kt.KitchenTicketId = @TicketId AND kt.RestaurantId=@RestaurantId AND kt.IsDeleted = 0 AND t.IsDeleted=0",
                P("@Status", tableStatus),P("@UserId",CurrentUserId),P("@TicketId", id),P("@RestaurantId",CurrentRestaurantId));
        }
        return Success(null, "Kitchen ticket, order and linked table status updated.");
    }

    [HttpGet("bills/{id:int}")]
    public async Task<IActionResult> Bill(int id)
    {
        var rows=await Db.QueryAsync(@"SELECT b.BillId,b.InvoiceNumber,b.OrderId,b.Subtotal,b.DiscountAmount AS Discount,b.TaxAmount AS Tax,
b.TotalAmount AS Total,b.AmountPaid,b.BillStatus AS Status,b.CreatedDate AS CreatedAt,
o.CustomerName,o.OrderType FROM dbo.Bills b LEFT JOIN dbo.Orders o ON o.OrderId=b.OrderId AND o.RestaurantId=b.RestaurantId
WHERE b.BillId=@Id AND b.RestaurantId=@RestaurantId AND b.IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        return rows.Count==0?NotFound():Success(rows[0]);
    }

    [HttpGet("bills")]
    public async Task<IActionResult> Bills([FromQuery]int pageNumber=1,[FromQuery]int pageSize=100,[FromQuery]DateTime? from=null,[FromQuery]DateTime? to=null)
    {
        var page=Math.Max(1,pageNumber);var size=Math.Clamp(pageSize,1,100);
        var rows=await Db.QueryAsync(@"SELECT b.BillId,b.InvoiceNumber,b.OrderId,b.Subtotal,b.DiscountAmount AS Discount,b.TaxAmount AS Tax,
b.TotalAmount AS Total,b.AmountPaid,b.BillStatus AS Status,b.CreatedDate AS CreatedAt,
o.CustomerName,o.OrderType,STRING_AGG(CONCAT(oi.ProductName,' × ',CONVERT(VARCHAR(20),oi.Quantity)),', ') AS ItemSummary
FROM dbo.Bills b LEFT JOIN dbo.Orders o ON o.OrderId=b.OrderId AND o.RestaurantId=b.RestaurantId
LEFT JOIN dbo.OrderItems oi ON oi.OrderId=o.OrderId AND oi.RestaurantId=o.RestaurantId AND oi.IsDeleted=0
WHERE b.RestaurantId=@RestaurantId AND b.IsDeleted=0
AND (@FromDate IS NULL OR b.CreatedDate>=@FromDate) AND (@ToDate IS NULL OR b.CreatedDate<@ToDate)
GROUP BY b.BillId,b.InvoiceNumber,b.OrderId,b.Subtotal,b.DiscountAmount,b.TaxAmount,b.TotalAmount,b.AmountPaid,b.BillStatus,b.CreatedDate,o.CustomerName,o.OrderType
ORDER BY b.CreatedDate DESC OFFSET @Offset ROWS FETCH NEXT @Take ROWS ONLY",
            P("@RestaurantId",CurrentRestaurantId),P("@FromDate",from?.Date),P("@ToDate",to?.Date.AddDays(1)),P("@Offset",(page-1)*size),P("@Take",size+1));
        var hasMore=rows.Count>size;if(hasMore)rows.RemoveAt(size);
        return Success(new {items=rows,pageNumber=page,pageSize=size,hasMore});
    }

    [HttpPost("bills")]
    public async Task<IActionResult> AddBill(CreateBillRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.CustomerName) || r.CustomerName.Trim().Length > 150 ||
            r.OrderType?.Length > 30 || r.PaymentMethod?.Length > 30 ||
            r.Subtotal < 0 || r.Discount < 0 || r.Tax < 0 || r.Total <= 0 ||
            r.AmountPaid < 0 || r.AmountPaid > r.Total || r.Discount > r.Subtotal ||
            r.Total != r.Subtotal - r.Discount + r.Tax ||
            !new[] { "DineIn", "Dine-In", "Dine In", "Takeaway", "Take Away", "Delivery" }.Contains(r.OrderType, StringComparer.OrdinalIgnoreCase) ||
            !new[] { "Cash", "UPI", "Card", "Online", "Unpaid" }.Contains(r.PaymentMethod, StringComparer.OrdinalIgnoreCase) ||
            (r.PaymentMethod.Equals("Unpaid", StringComparison.OrdinalIgnoreCase) && r.AmountPaid > 0))
            return BadRequest(new { success = false, message = "Invalid bill details or totals. Total must equal subtotal minus discount plus tax." });

        if (!r.OrderId.HasValue || r.OrderId.Value <= 0)
            return BadRequest(new { success = false, message = "A saved restaurant order is required before generating an invoice." });

        var order = await Db.QueryAsync(
            @"SELECT OrderId,CustomerName,OrderType,Subtotal,DiscountAmount,TaxAmount,TotalAmount
              FROM dbo.Orders
              WHERE OrderId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Id", r.OrderId.Value), P("@RestaurantId", CurrentRestaurantId));
        if (order.Count == 0)
            return BadRequest(new { success = false, message = "Linked order does not exist in this restaurant." });

        var savedOrder = order[0];
        if (Convert.ToDecimal(savedOrder["Subtotal"]) != r.Subtotal ||
            Convert.ToDecimal(savedOrder["DiscountAmount"]) != r.Discount ||
            Convert.ToDecimal(savedOrder["TaxAmount"]) != r.Tax ||
            Convert.ToDecimal(savedOrder["TotalAmount"]) != r.Total)
            return BadRequest(new { success = false, message = "Bill amounts must match the linked order." });

        var existing = await Db.QueryAsync(
            "SELECT BillId FROM dbo.Bills WHERE OrderId=@OrderId AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@OrderId", r.OrderId.Value), P("@RestaurantId", CurrentRestaurantId));
        if (existing.Count > 0)
            return Conflict(new { success = false, message = "An invoice already exists for this order.", billId = existing[0]["BillId"] });

        var invoice = "INV-" + Guid.NewGuid().ToString("N").ToUpperInvariant();
        var status = r.AmountPaid >= r.Total ? "Paid" : r.AmountPaid > 0 ? "PartiallyPaid" : "Unpaid";
        var rows = await Db.QueryAsync(
            @"SET XACT_ABORT ON;
              BEGIN TRY
                  BEGIN TRANSACTION;
                  DECLARE @NewBill TABLE(BillId INT NOT NULL);
                  INSERT dbo.Bills
                  (
                      RestaurantId,OrderId,InvoiceNumber,Subtotal,DiscountAmount,TaxAmount,
                      TotalAmount,AmountPaid,BillStatus,CreatedBy,CreatedDate,IsDeleted
                  )
                  OUTPUT inserted.BillId INTO @NewBill(BillId)
                  VALUES
                  (
                      @RestaurantId,@OrderId,@Invoice,@Subtotal,@Discount,@Tax,
                      @Total,@AmountPaid,@Status,@UserId,SYSUTCDATETIME(),0
                  );

                  IF @AmountPaid > 0
                      INSERT dbo.Payments
                      (
                          RestaurantId,OrderId,BillId,PaymentMethod,Amount,PaymentStatus,
                          PaidDate,CreatedBy,CreatedDate,IsDeleted
                      )
                      SELECT @RestaurantId,@OrderId,BillId,@PaymentMethod,@AmountPaid,
                             N'Completed',SYSUTCDATETIME(),@UserId,SYSUTCDATETIME(),0
                      FROM @NewBill;

                  UPDATE dbo.Orders
                  SET PaymentStatus=CASE WHEN @Status=N'Paid' THEN N'Paid'
                                         WHEN @Status=N'PartiallyPaid' THEN N'PartiallyPaid'
                                         ELSE N'Pending' END,
                      UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
                  WHERE OrderId=@OrderId AND RestaurantId=@RestaurantId AND IsDeleted=0;

                  COMMIT TRANSACTION;
                  SELECT BillId,@Invoice AS InvoiceNumber,@Status AS Status FROM @NewBill;
              END TRY
              BEGIN CATCH
                  IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
                  THROW;
              END CATCH;",
            P("@RestaurantId", CurrentRestaurantId), P("@OrderId", r.OrderId.Value),
            P("@Invoice", invoice), P("@Subtotal", r.Subtotal), P("@Discount", r.Discount),
            P("@Tax", r.Tax), P("@Total", r.Total), P("@AmountPaid", r.AmountPaid),
            P("@Status", status), P("@PaymentMethod", r.PaymentMethod), P("@UserId", CurrentUserId));
        if (rows.Count == 0) return StatusCode(500, new { success = false, message = "Invoice could not be generated." });
        return CreatedResult(new { billId = rows[0]["BillId"], invoiceNumber = invoice, status },
            "Invoice generated successfully.");
    }

    [HttpPut("bills/{id:int}/pay")]
    public async Task<IActionResult> MarkBillPaid(int id)
    {
        var rows = await Db.QueryAsync(
            @"SELECT BillId,OrderId,TotalAmount,AmountPaid,BillStatus
              FROM dbo.Bills
              WHERE BillId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Id", id), P("@RestaurantId", CurrentRestaurantId));
        if (rows.Count == 0) return NotFound();
        if (rows[0]["BillStatus"]?.ToString() == "Paid")
            return Success(null, "Bill is already paid.");

        var balance = Convert.ToDecimal(rows[0]["TotalAmount"]) - Convert.ToDecimal(rows[0]["AmountPaid"]);
        var orderId = rows[0]["OrderId"] is null ? (int?)null : Convert.ToInt32(rows[0]["OrderId"]);
        await Db.ExecuteAsync(
            @"SET XACT_ABORT ON;
              BEGIN TRY
                  BEGIN TRANSACTION;
                  UPDATE dbo.Bills
                  SET AmountPaid=TotalAmount,BillStatus=N'Paid',
                      UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
                  WHERE BillId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0;

                  IF @Balance > 0
                      INSERT dbo.Payments
                      (
                          RestaurantId,OrderId,BillId,PaymentMethod,Amount,PaymentStatus,
                          PaidDate,CreatedBy,CreatedDate,IsDeleted
                      )
                      VALUES(@RestaurantId,@OrderId,@Id,N'Cash',@Balance,N'Completed',
                             SYSUTCDATETIME(),@UserId,SYSUTCDATETIME(),0);

                  IF @OrderId IS NOT NULL
                      UPDATE dbo.Orders
                      SET PaymentStatus=N'Paid',
                          OrderStatus=CASE WHEN OrderStatus=N'Served' THEN N'Completed' ELSE OrderStatus END,
                          UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
                      WHERE OrderId=@OrderId AND RestaurantId=@RestaurantId AND IsDeleted=0;

                  UPDATE t
                  SET TableStatus=N'Available',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
                  FROM dbo.RestaurantTables t
                  INNER JOIN dbo.Orders o ON o.RestaurantTableId=t.RestaurantTableId AND o.RestaurantId=t.RestaurantId
                  WHERE o.OrderId=@OrderId AND o.RestaurantId=@RestaurantId
                    AND o.OrderStatus=N'Completed' AND t.IsDeleted=0;

                  COMMIT TRANSACTION;
              END TRY
              BEGIN CATCH
                  IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
                  THROW;
              END CATCH;",
            P("@Id", id), P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId),
            P("@OrderId", orderId), P("@Balance", balance));
        return Success(null, "Bill marked as paid.");
    }
}