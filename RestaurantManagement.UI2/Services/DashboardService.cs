using Microsoft.Maui.Graphics;

using RestaurantManagement.UI2.Models;

namespace RestaurantManagement.UI2.Services;

// Static sample data for the first UI milestone. API integration will be added later.
public sealed class DashboardService : IDashboardService
{
    public IReadOnlyList<DashboardStat> GetStats() =>
    [
        new() { Title = "TOTAL REVENUE", Value = "₹48,560", Trend = "↗ 12.8% vs yesterday", Icon = "₹" },
        new() { Title = "TOTAL ORDERS", Value = "186", Trend = "↗ 8.2% vs yesterday", Icon = "▤" },
        new() { Title = "AVG. ORDER VALUE", Value = "₹261", Trend = "↗ 3.4% vs yesterday", Icon = "◈" },
        new() { Title = "ACTIVE TABLES", Value = "12 / 18", Trend = "6 tables available", TrendColor = Color.FromArgb("#707078"), Icon = "▦" }
    ];

    public IReadOnlyList<RecentOrder> GetRecentOrders() =>
    [
        new() { OrderNumber = "#ORD-1048", CustomerName = "Aarav Sharma", OrderType = "Dine-in", Amount = "₹840", Status = "Completed" },
        new() { OrderNumber = "#ORD-1047", CustomerName = "Priya Verma", OrderType = "Pickup", Amount = "₹520", Status = "Preparing", StatusColor = Color.FromArgb("#C47A16") },
        new() { OrderNumber = "#ORD-1046", CustomerName = "Rohan Gupta", OrderType = "Delivery", Amount = "₹1,260", Status = "Completed" }
    ];

    public IReadOnlyList<RevenueDay> GetWeeklyRevenue() =>
    [
        new() { Day = "Mon", BarHeight = 46 },
        new() { Day = "Tue", BarHeight = 72 },
        new() { Day = "Wed", BarHeight = 58 },
        new() { Day = "Thu", BarHeight = 91 },
        new() { Day = "Fri", BarHeight = 68 },
        new() { Day = "Sat", BarHeight = 108, BarColor = Color.FromArgb("#6264A7") },
        new() { Day = "Sun", BarHeight = 82 }
    ];
}