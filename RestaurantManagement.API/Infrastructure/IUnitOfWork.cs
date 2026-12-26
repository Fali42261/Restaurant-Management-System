namespace RestaurantManagement.API.Infrastructure;

/// <summary>
/// Executes a service-level use case in one ambient SQL transaction.
/// SQL connections opened by SqlDataAccess automatically enlist in this transaction.
/// </summary>
public interface IUnitOfWork
{
    Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default);
}