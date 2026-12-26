using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapDigit.Application.Configuration;

namespace SwapDigit.Api.Controllers;

[ApiController]
[Route(ApiConfiguration.Routes.Dashboard)]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    [HttpGet(ApiConfiguration.Routes.DashboardSummary)]
    public IActionResult GetSummary()
    {
        // Phase 1 contract: real API response with zero values until restaurant data modules are introduced.
        return Ok(new DashboardSummary(
            Revenue: 0m,
            Orders: 0,
            AverageOrderValue: 0m,
            ActiveTables: 0,
            AvailableTables: 0,
            RecentOrders: Array.Empty<RecentOrderDto>(),
            WeeklyRevenue: Array.Empty<RevenueDayDto>(),
            GeneratedAtUtc: DateTimeOffset.UtcNow));
    }
}

public sealed record DashboardSummary(decimal Revenue, int Orders, decimal AverageOrderValue,
    int ActiveTables, int AvailableTables, IReadOnlyList<RecentOrderDto> RecentOrders,
    IReadOnlyList<RevenueDayDto> WeeklyRevenue, DateTimeOffset GeneratedAtUtc);
public sealed record RecentOrderDto(string OrderNumber, string CustomerName, string OrderType,
    decimal Amount, string Status);
public sealed record RevenueDayDto(string Day, decimal Revenue);
