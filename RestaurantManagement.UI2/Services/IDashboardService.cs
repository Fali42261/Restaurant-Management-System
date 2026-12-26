using RestaurantManagement.UI2.Models;

namespace RestaurantManagement.UI2.Services;

public interface IDashboardService
{
    IReadOnlyList<DashboardStat> GetStats();
    IReadOnlyList<RecentOrder> GetRecentOrders();
    IReadOnlyList<RevenueDay> GetWeeklyRevenue();
}