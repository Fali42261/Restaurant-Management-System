using Microsoft.Data.SqlClient;

namespace RestaurantManagement.API.Infrastructure;

/// <summary>SQL Server repository implementation backed by the shared connection/session-context infrastructure.</summary>
public sealed class SqlRepository(SqlDataAccess dataAccess) : ISqlRepository
{
    public Task<List<Dictionary<string, object?>>> QueryAsync(string sql, params SqlParameter[] parameters) =>
        dataAccess.QueryAsync(sql, parameters);

    public Task<int> ExecuteAsync(string sql, params SqlParameter[] parameters) =>
        dataAccess.ExecuteAsync(sql, parameters);

    public Task<object?> ScalarAsync(string sql, params SqlParameter[] parameters) =>
        dataAccess.ScalarAsync(sql, parameters);

    public Task<List<Dictionary<string, object?>>> QueryProcedureAsync(string procedureName, params SqlParameter[] parameters) =>
        dataAccess.QueryProcedureAsync(procedureName, parameters);
}
