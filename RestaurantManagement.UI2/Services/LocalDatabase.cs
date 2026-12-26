using SQLite;
using RestaurantManagement.UI2.Models;
namespace RestaurantManagement.UI2.Services;
public sealed class LocalDatabase : ILocalDatabase
{
    private readonly SQLiteAsyncConnection _connection;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;
    public LocalDatabase() => _connection = new SQLiteAsyncConnection(Path.Combine(FileSystem.AppDataDirectory, "swapdigit-pos.db3"));
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized) return;
        await _initializeLock.WaitAsync(cancellationToken);
        try { if (!_initialized) { await _connection.CreateTableAsync<OutboxMessage>(); _initialized = true; } }
        finally { _initializeLock.Release(); }
    }
    public async Task<int> InsertOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        return await _connection.InsertAsync(message);
    }
    public async Task<IReadOnlyList<OutboxMessage>> GetPendingOutboxAsync(int take = 100, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        return await _connection.Table<OutboxMessage>().Where(x => x.Status == "Pending" || x.Status == "Failed")
            .OrderBy(x => x.CreatedUtc).Take(Math.Clamp(take, 1, 500)).ToListAsync();
    }
    public async Task UpdateOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        await _connection.UpdateAsync(message);
    }
}