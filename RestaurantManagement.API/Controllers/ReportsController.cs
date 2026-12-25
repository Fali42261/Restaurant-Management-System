using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Controllers;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Modules.Reports.Services;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles = "Owner,Manager,Staff")]
[Route("api/v1/reports")]
public sealed class ReportsController(
    SqlDataAccess db,
    ReportsService reports) : ApiControllerBase(db)
{
    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ReportsService.IsValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await reports.GetSalesAsync(CurrentRestaurantId, from, to));
    }

    [HttpGet("top-products")]
    public async Task<IActionResult> TopProducts([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ReportsService.IsValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await reports.GetTopProductsAsync(CurrentRestaurantId, from, to));
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ReportsService.IsValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await reports.GetSummaryAsync(CurrentRestaurantId, from, to));
    }

    [HttpGet("payments")]
    public async Task<IActionResult> Payments([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ReportsService.IsValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await reports.GetPaymentsAsync(CurrentRestaurantId, from, to));
    }

    [HttpGet("order-statuses")]
    public async Task<IActionResult> OrderStatuses([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ReportsService.IsValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await reports.GetOrderStatusesAsync(CurrentRestaurantId, from, to));
    }

    [HttpGet("staff-performance")]
    public async Task<IActionResult> StaffPerformance([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (!ReportsService.IsValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await reports.GetStaffPerformanceAsync(CurrentRestaurantId, from, to));
    }
}
