using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize, Route("api/v1/pos")]
public sealed class PosController(SqlDataAccess db) : ApiControllerBase(db)
{
    private static string? Normalize(string? value, string[] allowed)
    {
        if(string.IsNullOrWhiteSpace(value))return null;
        var match=allowed.FirstOrDefault(x=>x.Equals(value.Trim(),StringComparison.OrdinalIgnoreCase));
        if(match is not null)return match;
        return value.Trim().Replace(" ","").Replace("-","") switch
        {
            "Dinein"=>"DineIn","Takeaway"=>"Takeaway",_=>null
        };
    }

    [HttpGet("bills")]
    public async Task<IActionResult> GetBills([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await Db.QueryAsync(@"
;WITH LatestPayment AS
(
    SELECT BillId, PaymentMethod, CashReceived, ChangeAmount,
           ROW_NUMBER() OVER(PARTITION BY BillId ORDER BY PaidDate DESC, PaymentId DESC) AS RowNumber
    FROM dbo.Payments
    WHERE RestaurantId = @RestaurantId AND IsDeleted = 0
),
ItemSummary AS
(
    SELECT OrderId,
           STRING_AGG(CONCAT(ProductName, N' × ', CONVERT(NVARCHAR(20), Quantity)), N', ') AS ItemSummary
    FROM dbo.OrderItems
    WHERE RestaurantId = @RestaurantId AND IsDeleted = 0
    GROUP BY OrderId
)
SELECT b.BillId,
       b.InvoiceNumber,
       b.OrderId,
       COALESCE(o.CustomerName, N'Walk-in Guest') AS CustomerName,
       COALESCE(o.OrderType, N'Unassigned') AS OrderType,
       b.Subtotal,
       b.DiscountAmount AS Discount,
       b.TaxAmount AS Tax,
       b.TotalAmount AS Total,
       COALESCE(lp.PaymentMethod, CASE WHEN b.AmountPaid > 0 THEN N'Unspecified' ELSE N'Unpaid' END) AS PaymentMethod,
       COALESCE(lp.CashReceived,0) AS CashReceived,
       COALESCE(lp.ChangeAmount,0) AS ChangeAmount,
       b.AmountPaid,
       b.BillStatus AS Status,
       COALESCE(items.ItemSummary, N'') AS ItemSummary,
       b.CreatedDate AS CreatedAt
FROM dbo.Bills b
LEFT JOIN dbo.Orders o
    ON o.OrderId = b.OrderId AND o.RestaurantId = b.RestaurantId
LEFT JOIN LatestPayment lp
    ON lp.BillId = b.BillId AND lp.RowNumber = 1
LEFT JOIN ItemSummary items
    ON items.OrderId = b.OrderId
WHERE b.RestaurantId = @RestaurantId AND b.IsDeleted = 0
ORDER BY b.CreatedDate DESC, b.BillId DESC
OFFSET @Offset ROWS FETCH NEXT @Take ROWS ONLY;",
            P("@RestaurantId", CurrentRestaurantId),
            P("@Offset", (page - 1) * size),
            P("@Take", size + 1));

        var hasMore = rows.Count > size;
        if (hasMore) rows.RemoveAt(size);
        return Success(new { items = rows, pageNumber = page, pageSize = size, hasMore });
    }

    [HttpPut("bills/{id:int}/pay")]
    public async Task<IActionResult> MarkBillPaid(int id)
    {
        var rows=await Db.QueryAsync(@"SELECT BillId,TotalAmount,AmountPaid,BillStatus FROM dbo.Bills
WHERE BillId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
        if(rows.Count==0)return NotFound();
        if(rows[0]["BillStatus"]?.ToString()=="Paid")return Success(null,"Bill is already paid.");
        var total=Convert.ToDecimal(rows[0]["TotalAmount"]);
        var alreadyPaid=Convert.ToDecimal(rows[0]["AmountPaid"]);
        var balance=total-alreadyPaid;
        await Db.ExecuteAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.Bills SET AmountPaid=TotalAmount,BillStatus='Paid',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
WHERE BillId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0;
IF EXISTS(SELECT 1 FROM dbo.Bills WHERE BillId=@Id AND OrderId IS NOT NULL)
BEGIN
 UPDATE o SET PaymentStatus='Paid',OrderStatus=CASE WHEN OrderStatus='Served' THEN 'Completed' ELSE OrderStatus END,
 UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
 FROM dbo.Orders o INNER JOIN dbo.Bills b ON b.OrderId=o.OrderId
 WHERE b.BillId=@Id AND o.RestaurantId=@RestaurantId;
END
UPDATE t SET TableStatus='Available',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
FROM dbo.RestaurantTables t
INNER JOIN dbo.Orders o ON o.RestaurantTableId=t.RestaurantTableId AND o.RestaurantId=t.RestaurantId
INNER JOIN dbo.Bills b ON b.OrderId=o.OrderId AND b.RestaurantId=o.RestaurantId
WHERE b.BillId=@Id AND o.OrderStatus='Completed' AND t.IsDeleted=0;
INSERT dbo.Payments(RestaurantId,OrderId,BillId,PaymentMethod,Amount,PaymentStatus,PaidDate,CashReceived,ChangeAmount,CreatedBy,CreatedDate,IsDeleted)
SELECT @RestaurantId,OrderId,BillId,'Cash',@Balance,'Completed',SYSUTCDATETIME(),@Balance,0,@UserId,SYSUTCDATETIME(),0
FROM dbo.Bills WHERE BillId=@Id AND @Balance>0;
COMMIT TRANSACTION;",
            P("@Id",id),P("@RestaurantId",CurrentRestaurantId),P("@UserId",CurrentUserId),P("@Balance",balance));
        return Success(null,"Bill marked as paid.");
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(PosCheckoutRequest request)
    {
        if(request.Items is null||request.Items.Count is <1 or >100||
            request.Items.Any(x=>x.ProductId<=0||x.Quantity is <1 or >1000||x.Notes?.Length>500))
            return BadRequest(new {success=false,message="Add 1 to 100 valid product lines. Quantity must be from 1 to 1000."});
        var type=Normalize(request.OrderType,new[]{"DineIn","Takeaway","Delivery"});
        var payment=Normalize(request.PaymentMethod,new[]{"Cash","UPI","Card","Online","Unpaid"});
        if(type is null||payment is null)return BadRequest(new {success=false,message="Select a valid order type and payment method."});
        if(request.CustomerName?.Length>150||request.Discount<0||request.Tax<0||request.CashReceived<0||request.AmountPaid<0)
            return BadRequest(new {success=false,message="Customer name, discount, tax, paid amount or cash amount is invalid."});
        if(type=="DineIn"&&!request.TableId.HasValue)return BadRequest(new {success=false,message="Select a table for dine-in orders."});

        var ids=request.Items.Select(x=>x.ProductId).Distinct().ToArray();
        var productParams=ids.Select((id,index)=>P("@P"+index,id)).ToArray();
        var products=await Db.QueryAsync("SELECT ProductId,ProductName,Price FROM dbo.Products WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND IsAvailable=1 AND ProductId IN ("+
            string.Join(",",ids.Select((_,index)=>"@P"+index))+")",productParams.Append(P("@RestaurantId",CurrentRestaurantId)).ToArray());
        if(products.Count!=ids.Length)return BadRequest(new {success=false,message="One or more products are unavailable or do not belong to this restaurant."});
        if(request.TableId.HasValue)
        {
            var table=await Db.ScalarAsync("SELECT COUNT(1) FROM dbo.RestaurantTables WHERE RestaurantTableId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
                P("@Id",request.TableId.Value),P("@RestaurantId",CurrentRestaurantId));
            if(Convert.ToInt32(table)==0)return BadRequest(new {success=false,message="Selected table does not exist in this restaurant."});
        }
        var byId=products.ToDictionary(x=>Convert.ToInt32(x["ProductId"]),x=>x);
        var subtotal=request.Items.Sum(x=>Convert.ToDecimal(byId[x.ProductId]["Price"])*x.Quantity);
        if(request.Discount>subtotal)return BadRequest(new {success=false,message="Discount cannot exceed subtotal."});
        var total=subtotal-request.Discount+request.Tax;
        if(total<=0)return BadRequest(new {success=false,message="Order total must be greater than zero."});
        var amountPaid=request.AmountPaid;
        // Backward compatibility: older clients that omit AmountPaid but select a paid method
        // continue to record a full payment. New POS clients send the exact paid amount.
        if(amountPaid==0m&&payment!="Unpaid")amountPaid=total;
        var paymentStatus=amountPaid>=total?"Paid":amountPaid>0?"PartiallyPaid":"Pending";
        var billStatus=amountPaid>=total?"Paid":amountPaid>0?"PartiallyPaid":"Unpaid";
        var changeAmount=payment=="Cash"?Math.Max(0m,request.CashReceived-amountPaid):0m;
        if(request.AmountPaid>total)return BadRequest(new {success=false,message="Amount paid cannot exceed the payable amount."});
        if(!request.GenerateInvoice&&payment!="Unpaid")return BadRequest(new {success=false,message="Select Unpaid when deferring invoice generation to the cashier."});
        if(request.AmountPaid>0&&payment=="Unpaid")return BadRequest(new {success=false,message="Select a payment method when recording a payment."});
        if(payment=="Cash"&&request.AmountPaid>0&&request.CashReceived<request.AmountPaid)return BadRequest(new {success=false,message="Cash received must cover the amount being paid."});

        var lines=request.Items.Select(x=>new {
            ProductId=x.ProductId,ProductName=byId[x.ProductId]["ProductName"]?.ToString(),
            Quantity=x.Quantity,UnitPrice=Convert.ToDecimal(byId[x.ProductId]["Price"]),
            LineTotal=Convert.ToDecimal(byId[x.ProductId]["Price"])*x.Quantity,Notes=x.Notes
        });
        var json=JsonSerializer.Serialize(lines);
        var rows=await Db.QueryAsync(@"SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @OrderId INT,@BillId INT=NULL,@TicketId INT,@OrderNumber NVARCHAR(40),@InvoiceNumber NVARCHAR(50)=NULL;
SET @OrderNumber='ORD-'+UPPER(REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''));
INSERT dbo.Orders(RestaurantId,OrderNumber,OrderType,RestaurantTableId,CustomerName,Subtotal,DiscountAmount,TaxAmount,TotalAmount,OrderStatus,PaymentStatus,CreatedBy,CreatedDate,IsDeleted)
VALUES(@RestaurantId,@OrderNumber,@OrderType,@TableId,@CustomerName,@Subtotal,@Discount,@Tax,@Total,'Placed',
@PaymentStatus,@UserId,SYSUTCDATETIME(),0);
SET @OrderId=CONVERT(INT,SCOPE_IDENTITY());
INSERT dbo.OrderItems(RestaurantId,OrderId,ProductId,ProductName,Quantity,UnitPrice,DiscountAmount,LineTotal,Notes,CreatedBy,CreatedDate,IsDeleted)
SELECT @RestaurantId,@OrderId,j.ProductId,j.ProductName,j.Quantity,j.UnitPrice,0,j.LineTotal,j.Notes,@UserId,SYSUTCDATETIME(),0
FROM OPENJSON(@ItemsJson) WITH(ProductId INT '$.ProductId',ProductName NVARCHAR(160) '$.ProductName',Quantity DECIMAL(18,3) '$.Quantity',UnitPrice DECIMAL(18,2) '$.UnitPrice',LineTotal DECIMAL(18,2) '$.LineTotal',Notes NVARCHAR(500) '$.Notes') j;
INSERT dbo.KitchenTickets(RestaurantId,OrderId,TicketNumber,TicketStatus,CreatedBy,CreatedDate,IsDeleted)
VALUES(@RestaurantId,@OrderId,'KOT-'+@OrderNumber,'New',@UserId,SYSUTCDATETIME(),0);
SET @TicketId=CONVERT(INT,SCOPE_IDENTITY());
IF @TableId IS NOT NULL UPDATE dbo.RestaurantTables SET TableStatus='Order Placed',UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RestaurantTableId=@TableId AND RestaurantId=@RestaurantId;
IF @GenerateInvoice=1
BEGIN
 SET @InvoiceNumber='INV-'+UPPER(REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''));
 INSERT dbo.Bills(RestaurantId,OrderId,InvoiceNumber,Subtotal,DiscountAmount,TaxAmount,TotalAmount,AmountPaid,BillStatus,CreatedBy,CreatedDate,IsDeleted)
 VALUES(@RestaurantId,@OrderId,@InvoiceNumber,@Subtotal,@Discount,@Tax,@Total,@AmountPaid,@BillStatus,@UserId,SYSUTCDATETIME(),0);
 SET @BillId=CONVERT(INT,SCOPE_IDENTITY());
 IF @AmountPaid>0
 BEGIN
  INSERT dbo.Payments(RestaurantId,OrderId,BillId,PaymentMethod,Amount,PaymentStatus,PaidDate,CashReceived,ChangeAmount,CreatedBy,CreatedDate,IsDeleted)
  VALUES(@RestaurantId,@OrderId,@BillId,@PaymentMethod,@AmountPaid,'Completed',SYSUTCDATETIME(),@CashReceived,@ChangeAmount,@UserId,SYSUTCDATETIME(),0);
 END
END
COMMIT TRANSACTION;
SELECT @OrderId AS OrderId,@OrderNumber AS OrderNumber,@TicketId AS TicketId,@BillId AS BillId,@InvoiceNumber AS InvoiceNumber,
 @Subtotal AS Subtotal,@Discount AS Discount,@Tax AS Tax,@Total AS Total,
 @PaymentStatus AS PaymentStatus,@AmountPaid AS AmountPaid,@BillStatus AS BillStatus,@ChangeAmount AS ChangeAmount,'New' AS KotStatus;",
            P("@RestaurantId",CurrentRestaurantId),P("@UserId",CurrentUserId),
            P("@OrderType",type),P("@TableId",request.TableId),P("@CustomerName",request.CustomerName?.Trim()),
            P("@Subtotal",subtotal),P("@Discount",request.Discount),P("@Tax",request.Tax),P("@Total",total),
            P("@PaymentMethod",payment),P("@AmountPaid",amountPaid),P("@BillStatus",billStatus),P("@PaymentStatus",paymentStatus),
            P("@CashReceived",request.CashReceived),P("@ChangeAmount",changeAmount),P("@GenerateInvoice",request.GenerateInvoice),P("@ItemsJson",json));
        if(rows.Count==0)return StatusCode(500,new {success=false,message="Checkout did not return a saved order."});
        return CreatedResult(rows[0],request.GenerateInvoice
            ? "Order, KOT and invoice saved successfully."
            : "Order and KOT saved successfully. Generate the invoice at billing.");
    }
}

public sealed record PosCheckoutRequest(string? CustomerName,string OrderType,int? TableId,decimal Discount,decimal Tax,string PaymentMethod,decimal CashReceived,List<PosCheckoutItemRequest> Items,decimal AmountPaid=0m,bool GenerateInvoice=true);
public sealed record PosCheckoutItemRequest(int ProductId,int Quantity,string? Notes);
