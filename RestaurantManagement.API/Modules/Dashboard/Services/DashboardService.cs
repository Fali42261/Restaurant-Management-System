using RestaurantManagement.API.Infrastructure;

namespace RestaurantManagement.API.Modules.Dashboard.Services;

public sealed class DashboardService(SqlDataAccess db)
{
    public async Task<Dictionary<string, object?>?> GetSummaryAsync(int restaurantId)
    {
        if (restaurantId <= 0)
            throw new ArgumentOutOfRangeException(nameof(restaurantId));

        var rows = await db.QueryProcedureAsync(
            "dbo.usp_Dashboard_Summary",
            SqlDataAccess.P("@RestaurantId", restaurantId));

        return rows.FirstOrDefault();
    }
}
