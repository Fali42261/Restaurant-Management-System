using RestaurantManagement.API.Modules.Reports.Repositories;

namespace RestaurantManagement.API.Modules.Reports.Services;

public sealed class ReportsService(IReportsRepository repository)
{
    public static bool IsValidRange(DateTime from, DateTime to) =>
        from != default && to != default && from.Date <= to.Date && to.Date <= from.Date.AddMonths(24);

    public async Task<Dictionary<string, object?>?> GetDashboardAsync(int restaurantId) =>
        (await repository.GetDashboardAsync(restaurantId)).FirstOrDefault();

    public Task<List<Dictionary<string, object?>>> GetSalesAsync(int restaurantId, DateTime from, DateTime to) =>
        repository.GetByRangeAsync("dbo.usp_Dashboard_Sales", restaurantId, from, to);

    public Task<List<Dictionary<string, object?>>> GetTopProductsAsync(int restaurantId, DateTime from, DateTime to) =>
        repository.GetByRangeAsync("dbo.usp_Dashboard_TopProducts", restaurantId, from, to);

    public async Task<Dictionary<string, object?>?> GetSummaryAsync(int restaurantId, DateTime from, DateTime to) =>
        (await repository.GetByRangeAsync("dbo.usp_Reports_Summary", restaurantId, from, to)).FirstOrDefault();

    public Task<List<Dictionary<string, object?>>> GetPaymentsAsync(int restaurantId, DateTime from, DateTime to) =>
        repository.GetByRangeAsync("dbo.usp_Reports_PaymentBreakdown", restaurantId, from, to);

    public Task<List<Dictionary<string, object?>>> GetOrderStatusesAsync(int restaurantId, DateTime from, DateTime to) =>
        repository.GetByRangeAsync("dbo.usp_Reports_OrderStatuses", restaurantId, from, to);

    public Task<List<Dictionary<string, object?>>> GetStaffPerformanceAsync(int restaurantId, DateTime from, DateTime to) =>
        repository.GetByRangeAsync("dbo.usp_Reports_StaffPerformance", restaurantId, from, to);
}
