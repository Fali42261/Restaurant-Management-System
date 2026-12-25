using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Controllers;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Modules.Dashboard.Services;

namespace RestaurantManagement.API.Modules.Dashboard.Controllers;

[Authorize(Roles = "Owner,Manager,Staff")]
[Route("api/v1/reports")]
public sealed class DashboardController(
    SqlDataAccess db,
    DashboardService dashboard) : ApiControllerBase(db)
{
    // Keep the existing route to avoid breaking current UI clients.
    [HttpGet("dashboard")]
    public async Task<IActionResult> Summary()
    {
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        return Success(await dashboard.GetSummaryAsync(CurrentRestaurantId));
    }
}
