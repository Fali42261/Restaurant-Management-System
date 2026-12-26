using Microsoft.Data.SqlClient;

namespace RestaurantManagement.API.Infrastructure;

/// <summary>Repository boundary for parameterized SQL and stored-procedure access.</summary>
public interface ISqlRepository
{
    Task<List<Dictionary<string, object?>>> QueryAsync(string sql, params SqlParameter[] parameters);
    Task<int> ExecuteAsync(string sql, params SqlParameter[] parameters);
    Task<object?> ScalarAsync(string sql, params SqlParameter[] parameters);
    Task<List<Dictionary<string, object?>>> QueryProcedureAsync(string procedureName, params SqlParameter[] parameters);
}
