using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Application.Configuration;

namespace SwapDigit.Infrastructure.Persistence;

public sealed class SqlUnitOfWork : IUnitOfWork
{
    private readonly SqlConnection _connection;
    private SqlTransaction? _transaction;

    public SqlUnitOfWork(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ApiConfiguration.Keys.DefaultConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Configure the SQL Server connection string using User Secrets or environment variables before accessing persistence.");

        var connectionBuilder = new SqlConnectionStringBuilder(connectionString);
        if (!string.Equals(connectionBuilder.InitialCatalog, ApiConfiguration.DatabaseName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"The API must connect to the {ApiConfiguration.DatabaseName} database. Set Initial Catalog in the connection string accordingly.");

        _connection = new SqlConnection(connectionBuilder.ConnectionString);
    }

    public DbConnection Connection => _connection;
    public DbTransaction? CurrentTransaction => _transaction;

    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        if (_connection.State != ConnectionState.Open)
            await _connection.OpenAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        await OpenAsync(cancellationToken);
        if (_transaction is not null)
            throw new InvalidOperationException("A transaction is already active.");

        _transaction = (SqlTransaction)await _connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("No active transaction.");

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            return;

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            try { await _transaction.RollbackAsync(); }
            finally
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        await _connection.DisposeAsync();
    }
}
