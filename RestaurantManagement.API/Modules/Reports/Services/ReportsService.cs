using RestaurantManagement.API.Infrastructure;

namespace RestaurantManagement.API.Modules.Reports.Services;

public sealed class ReportsService(ISqlRepository db)
{
    public static bool IsValidRange(DateTime from, DateTime to) =>
        from != default && to != default && from.Date <= to.Date && to.Date <= from.Date.AddMonths(24);

    public async Task<Dictionary<string, object?>?> GetDashboardAsync(int restaurantId)
    {
        if (restaurantId <= 0) throw new ArgumentOutOfRangeException(nameof(restaurantId));
        var rows = await db.QueryProcedureAsync("dbo.usp_Dashboard_Summary", SqlDataAccess.P("@RestaurantId", restaurantId));
        return rows.FirstOrDefault();
    }

    public Task<List<Dictionary<string, object?>>> GetSalesAsync(int restaurantId, DateTime from, DateTime to) =>
        QueryRangeAsync("dbo.usp_Dashboard_Sales", restaurantId, from, to);

    public Task<List<Dictionary<string, object?>>> GetTopProductsAsync(int restaurantId, DateTime from, DateTime to) =>
        QueryRangeAsync("dbo.usp_Dashboard_TopProducts", restaurantId, from, to);

    public async Task<Dictionary<string, object?>?> GetSummaryAsync(int restaurantId, DateTime from, DateTime to)
    {
        var rows = await QueryRangeAsync("dbo.usp_Reports_Summary", restaurantId, from, to);
        return rows.FirstOrDefault();
    }

    public Task<List<Dictionary<string, object?>>> GetPaymentsAsync(int restaurantId, DateTime from, DateTime to) =>
        QueryRangeAsync("dbo.usp_Reports_PaymentBreakdown", restaurantId, from, to);

    public Task<List<Dictionary<string, object?>>> GetOrderStatusesAsync(int restaurantId, DateTime from, DateTime to) =>
        QueryRangeAsync("dbo.usp_Reports_OrderStatuses", restaurantId, from, to);

    public Task<List<Dictionary<string, object?>>> GetStaffPerformanceAsync(int restaurantId, DateTime from, DateTime to) =>
        QueryRangeAsync("dbo.usp_Reports_StaffPerformance", restaurantId, from, to);

    private Task<List<Dictionary<string, object?>>> QueryRangeAsync(
        string procedure, int restaurantId, DateTime from, DateTime to)
    {
        if (restaurantId <= 0)
            throw new ArgumentOutOfRangeException(nameof(restaurantId));
        if (!IsValidRange(from, to))
            throw new ArgumentException("Date range is invalid or exceeds 24 months.");

        return db.QueryProcedureAsync(
            procedure,
            SqlDataAccess.P("@RestaurantId", restaurantId),
            SqlDataAccess.P("@FromUtc", from.Date),
            SqlDataAccess.P("@ToUtcExclusive", to.Date.AddDays(1)));
    }
}
