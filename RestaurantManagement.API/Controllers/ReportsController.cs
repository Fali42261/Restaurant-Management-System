using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Modules.Reports.Services;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles = "Owner,Manager,Staff"), Route("api/v1/reports")]
public sealed class ReportsController(SqlDataAccess db, ReportsService reports) : ApiControllerBase(db)
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        if (CurrentRestaurantId <= 0) return BadRequest(new { success = false, message = "Select a restaurant first." });
        return Success(await reports.GetDashboardAsync(CurrentRestaurantId));
    }

    [HttpGet("sales")]
    public Task<IActionResult> Sales([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        ExecuteRangeAsync(() => reports.GetSalesAsync(CurrentRestaurantId, from, to), from, to);

    [HttpGet("top-products")]
    public Task<IActionResult> TopProducts([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        ExecuteRangeAsync(() => reports.GetTopProductsAsync(CurrentRestaurantId, from, to), from, to);

    [HttpGet("summary")]
    public Task<IActionResult> Summary([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        ExecuteRangeAsync(async () => await reports.GetSummaryAsync(CurrentRestaurantId, from, to), from, to);

    [HttpGet("payments")]
    public Task<IActionResult> Payments([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        ExecuteRangeAsync(() => reports.GetPaymentsAsync(CurrentRestaurantId, from, to), from, to);

    [HttpGet("order-statuses")]
    public Task<IActionResult> OrderStatuses([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        ExecuteRangeAsync(() => reports.GetOrderStatusesAsync(CurrentRestaurantId, from, to), from, to);

    [HttpGet("staff-performance")]
    public Task<IActionResult> StaffPerformance([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        ExecuteRangeAsync(() => reports.GetStaffPerformanceAsync(CurrentRestaurantId, from, to), from, to);

    private async Task<IActionResult> ExecuteRangeAsync<T>(Func<Task<T>> action, DateTime from, DateTime to)
    {
        if (CurrentRestaurantId <= 0) return BadRequest(new { success = false, message = "Select a restaurant first." });
        if (!ReportsService.IsValidRange(from, to))
            return BadRequest(new { success = false, message = "Date range is invalid or exceeds 24 months." });
        return Success(await action());
    }
}
