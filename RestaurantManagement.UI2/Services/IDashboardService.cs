using RestaurantManagement.UI2.Models;

namespace RestaurantManagement.UI2.Services;

public interface IDashboardService
{
    Task<DashboardData> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public sealed record DashboardData(IReadOnlyList<DashboardStat> Stats,
    IReadOnlyList<RecentOrder> RecentOrders, IReadOnlyList<RevenueDay> WeeklyRevenue,
    DateTimeOffset GeneratedAtUtc);
