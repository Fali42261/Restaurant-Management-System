using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Maui.Graphics;
using RestaurantManagement.UI2.Models;

namespace RestaurantManagement.UI2.Services;

public sealed class DashboardService(HttpClient httpClient, IAuthenticationService authenticationService) : IDashboardService
{
    private static string BaseAddress =>
#if ANDROID
        "http://10.0.2.2:5078/";
#else
        "http://localhost:5078/";
#endif

    public async Task<DashboardData> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        httpClient.BaseAddress = new Uri(BaseAddress);
        var token = await authenticationService.GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token))
            throw new UnauthorizedAccessException("Please sign in again.");

        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var data = await httpClient.GetFromJsonAsync<DashboardResponse>("api/dashboard/summary", cancellationToken);
        if (data is null)
            throw new InvalidOperationException("The API returned an empty dashboard response.");

        var stats = new[]
        {
            new DashboardStat
            {
                Title = "TODAY'S SALES",
                Value = data.Revenue.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-IN")),
                Trend = "Today's revenue",
                Icon = "₹",
                TrendColor = Color.FromArgb("#16865B")
            },
            new DashboardStat
            {
                Title = "TOTAL ORDERS",
                Value = data.Orders.ToString(),
                Trend = "Orders received today",
                Icon = "▤"
            },
            new DashboardStat
            {
                Title = "PENDING ORDERS",
                Value = "—",
                Trend = "Pending count API not available",
                Icon = "◷",
                TrendColor = Color.FromArgb("#C47A16")
            },
            new DashboardStat
            {
                Title = "OCCUPIED TABLES",
                Value = $"{data.ActiveTables} / {data.ActiveTables + data.AvailableTables}",
                Trend = "Currently occupied",
                Icon = "▦"
            }
        };

        var orders = data.RecentOrders.Select(x => new RecentOrder
        {
            OrderNumber = x.OrderNumber,
            CustomerName = x.CustomerName,
            OrderType = x.OrderType,
            Amount = x.Amount.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-IN")),
            Status = x.Status
        }).ToArray();

        var revenue = data.WeeklyRevenue.Select(x => new RevenueDay
        {
            Day = x.Day,
            BarHeight = (double)x.Revenue,
            BarColor = Color.FromArgb("#087E8B")
        }).ToArray();

        return new DashboardData(stats, orders, revenue, data.GeneratedAtUtc);
    }

    private sealed record DashboardResponse(decimal Revenue, int Orders, decimal AverageOrderValue,
        int ActiveTables, int AvailableTables, IReadOnlyList<RecentOrderResponse> RecentOrders,
        IReadOnlyList<RevenueDayResponse> WeeklyRevenue, DateTimeOffset GeneratedAtUtc);

    private sealed record RecentOrderResponse(string OrderNumber, string CustomerName,
        string OrderType, decimal Amount, string Status);

    private sealed record RevenueDayResponse(string Day, decimal Revenue);
}