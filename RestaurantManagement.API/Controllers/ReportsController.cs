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

        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Dashboard_Summary",
            P("@RestaurantId", CurrentRestaurantId));
        return Success(rows.FirstOrDefault());
    }

    // Revenue chart data for the selected restaurant and requested date range.
    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });

        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await Db.QueryProcedureAsync(
            "dbo.usp_Dashboard_Sales",
            P("@RestaurantId", CurrentRestaurantId),
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1))));
    }

    // Popular products are calculated from fully paid orders for the selected restaurant.
    [HttpGet("top-products")]
    public async Task<IActionResult> TopProducts([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });

        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await Db.QueryProcedureAsync(
            "dbo.usp_Dashboard_TopProducts",
            P("@RestaurantId", CurrentRestaurantId),
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1))));
    }


    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Reports_Summary",
            P("@RestaurantId", CurrentRestaurantId),
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1)));
        return Success(rows.FirstOrDefault());
    }

    [HttpGet("payments")]
    public async Task<IActionResult> Payments([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await Db.QueryProcedureAsync(
            "dbo.usp_Reports_PaymentBreakdown",
            P("@RestaurantId", CurrentRestaurantId),
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1))));
    }

    [HttpGet("order-statuses")]
    public async Task<IActionResult> OrderStatuses([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await Db.QueryProcedureAsync(
            "dbo.usp_Reports_OrderStatuses",
            P("@RestaurantId", CurrentRestaurantId),
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1))));
    }

    [HttpGet("staff-performance")]
    public async Task<IActionResult> StaffPerformance([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await Db.QueryProcedureAsync(
            "dbo.usp_Reports_StaffPerformance",
            P("@RestaurantId", CurrentRestaurantId),
            P("@FromUtc", from.Date),
            P("@ToUtcExclusive", to.Date.AddDays(1))));
    }

    private static bool ValidRange(DateTime from, DateTime to) =>
        from != default && to != default && from.Date <= to.Date && to.Date <= from.Date.AddMonths(24);
}
