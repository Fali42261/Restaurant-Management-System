using RestaurantManagement.API.Infrastructure;

namespace RestaurantManagement.API.Modules.Reports.Repositories;

public interface IReportsRepository
{
    Task<List<Dictionary<string, object?>>> GetDashboardAsync(int restaurantId);
    Task<List<Dictionary<string, object?>>> GetByRangeAsync(string procedure, int restaurantId, DateTime from, DateTime to);
}

public sealed class ReportsRepository(ISqlRepository sql) : IReportsRepository
{
    public Task<List<Dictionary<string, object?>>> GetDashboardAsync(int restaurantId) =>
        sql.QueryProcedureAsync("dbo.usp_Dashboard_Summary", SqlDataAccess.P("@RestaurantId", restaurantId));

    public Task<List<Dictionary<string, object?>>> GetByRangeAsync(string procedure, int restaurantId, DateTime from, DateTime to) =>
        sql.QueryProcedureAsync(procedure,
            SqlDataAccess.P("@RestaurantId", restaurantId),
            SqlDataAccess.P("@FromUtc", from.Date),
            SqlDataAccess.P("@ToUtcExclusive", to.Date.AddDays(1)));
}
