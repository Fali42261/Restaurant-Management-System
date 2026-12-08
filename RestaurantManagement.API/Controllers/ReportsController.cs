using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles="Owner,Manager,Staff"), Route("api/v1/reports")]
public sealed class ReportsController(SqlDataAccess db) : ApiControllerBase(db)
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        var rows = await Db.QueryAsync(@"
SELECT
    (SELECT COUNT(1) FROM dbo.Orders
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0
       AND CreatedDate >= @TodayUtc AND CreatedDate < @TomorrowUtc) AS TodayOrders,
    (SELECT COALESCE(SUM(AmountPaid),0) FROM dbo.Bills
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0
       AND CreatedDate >= @TodayUtc AND CreatedDate < @TomorrowUtc) AS TodaySales,
    (SELECT COUNT(1) FROM dbo.Reservations
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0
       AND ReservationDate=@TodayDate) AS TodayReservations,
    (SELECT COUNT(1) FROM dbo.RestaurantTables
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND TableStatus=N'Available') AS AvailableTables,
    (SELECT COUNT(1) FROM dbo.Orders
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0
       AND OrderStatus NOT IN(N'Completed',N'Cancelled')) AS ActiveOrders,
    (SELECT COUNT(1) FROM dbo.RestaurantTables
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0) AS TotalTables,
    (SELECT COUNT(1) FROM dbo.RestaurantTables
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0 AND TableStatus<>N'Available') AS OccupiedTables,
    (SELECT COALESCE(SUM(GuestCount),0) FROM dbo.Reservations
     WHERE RestaurantId=@RestaurantId AND IsDeleted=0
       AND ReservationDate>=@TodayDate AND ReservationStatus IN(N'Pending',N'Confirmed')) AS UpcomingGuests;",
            P("@RestaurantId", CurrentRestaurantId),
            P("@TodayUtc", DateTime.UtcNow.Date),
            P("@TomorrowUtc", DateTime.UtcNow.Date.AddDays(1)),
            P("@TodayDate", DateTime.UtcNow.Date));
        return Success(rows.FirstOrDefault());
    }

    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });

        return Success(await Db.QueryProcedureAsync(
            "dbo.usp_Dashboard_Sales",
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1))));
    }

    [HttpGet("top-products")]
    public async Task<IActionResult> TopProducts([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });

        return Success(await Db.QueryProcedureAsync(
            "dbo.usp_Dashboard_TopProducts",
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1))));
    }

    private static bool ValidRange(DateTime from, DateTime to) =>
        from != default && to != default && from.Date <= to.Date && to.Date <= from.Date.AddMonths(24);
}
