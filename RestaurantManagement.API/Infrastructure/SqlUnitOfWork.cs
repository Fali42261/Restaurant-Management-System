using System.Transactions;

namespace RestaurantManagement.API.Infrastructure;

/// <summary>
/// Unit of Work boundary for coordinating repository calls made by one application use case.
/// SqlClient connections enlist in the ambient transaction by default.
/// Keep repository calls sequential and avoid parallel SQL operations inside this scope.
/// </summary>
public sealed class SqlUnitOfWork : IUnitOfWork
{
    public async Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        using var scope = CreateScope();
        cancellationToken.ThrowIfCancellationRequested();
        await operation(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        scope.Complete();
    }

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        using var scope = CreateScope();
        cancellationToken.ThrowIfCancellationRequested();
        var result = await operation(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        scope.Complete();
        return result;
    }

    private static TransactionScope CreateScope() =>
        new(
            TransactionScopeOption.Required,
            new TransactionOptions
            {
                IsolationLevel = System.Transactions.IsolationLevel.ReadCommitted,
                Timeout = TimeSpan.FromMinutes(2)
            },
            TransactionScopeAsyncFlowOption.Enabled);
}