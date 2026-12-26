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
        try
        {
            if (!_initialized)
            {
                await _connection.CreateTableAsync<OutboxMessage>();
                await _connection.CreateTableAsync<PosOrder>();
                await _connection.CreateTableAsync<PosBill>();
                await _connection.CreateTableAsync<PosOrderItem>();
                await _connection.CreateTableAsync<PosPayment>();
                await _connection.CreateTableAsync<PosKotTicket>();
                await EnsureColumnAsync("OutboxMessages", "OwnerId", "TEXT NOT NULL DEFAULT ''");
                await EnsureColumnAsync("PosOrders", "OwnerId", "TEXT NOT NULL DEFAULT ''");
                await EnsureColumnAsync("PosBills", "OwnerId", "TEXT NOT NULL DEFAULT ''");
                await EnsureColumnAsync("PosKotTickets", "OwnerId", "TEXT NOT NULL DEFAULT ''");
                await EnsureColumnAsync("PosKotTickets", "UpdatedUtc", "TEXT NOT NULL DEFAULT '2000-01-01T00:00:00.0000000Z'");
                _initialized = true;
            }
        }
        finally { _initializeLock.Release(); }
    }

    private async Task EnsureColumnAsync(string tableName, string columnName, string definition)
    {
        var columns = await _connection.GetTableInfoAsync(tableName);
        if (!columns.Any(column => string.Equals(column.Name, columnName, StringComparison.OrdinalIgnoreCase)))
            await _connection.ExecuteAsync($"ALTER TABLE {tableName} ADD COLUMN {columnName} {definition}");
    }

    public async Task<int> InsertOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        return await _connection.InsertAsync(message);
    }
    public async Task<IReadOnlyList<OutboxMessage>> GetPendingOutboxAsync(string ownerId, int take = 100, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        return await _connection.Table<OutboxMessage>().Where(x => x.OwnerId == ownerId && (x.Status == "Pending" || x.Status == "Failed" || x.Status == "Syncing"))
            .OrderBy(x => x.CreatedUtc).Take(Math.Clamp(take, 1, 500)).ToListAsync();
    }
    public async Task UpdateOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        await _connection.UpdateAsync(message);
    }
    public async Task SaveOrderAggregateAsync(PosOrder order, IReadOnlyList<PosOrderItem> items, PosBill bill, PosPayment? payment, PosKotTicket kot, OutboxMessage outbox, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await _connection.RunInTransactionAsync(connection =>
        {
            connection.Insert(order);
            connection.Insert(bill);
            foreach (var item in items) connection.Insert(item);
            if (payment is not null) connection.Insert(payment);
            connection.Insert(kot);
            connection.Insert(outbox);
        });
    }
    public async Task<IReadOnlyList<PosOrder>> GetOrdersAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        return await _connection.Table<PosOrder>().Where(x => x.OwnerId == ownerId).OrderByDescending(x => x.CreatedUtc).ToListAsync();
    }


    public async Task<IReadOnlyList<PosKotTicket>> GetKotTicketsAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return await _connection.Table<PosKotTicket>().Where(x => x.OwnerId == ownerId).OrderBy(x => x.CreatedUtc).ToListAsync();
    }

    public async Task SaveKotStatusAsync(PosKotTicket ticket, OutboxMessage outbox, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await _connection.RunInTransactionAsync(connection =>
        {
            connection.Update(ticket);
            connection.Insert(outbox);
        });
    }

    public async Task ApplyRemoteKotStatusAsync(string kotId, string status, DateTime updatedUtc, string ownerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var ticket = await _connection.Table<PosKotTicket>().Where(x => x.Id == kotId && x.OwnerId == ownerId).FirstOrDefaultAsync();
        if (ticket is null || ticket.UpdatedUtc >= updatedUtc) return;
        ticket.Status = status;
        ticket.UpdatedUtc = updatedUtc;
        await _connection.UpdateAsync(ticket);
    }
    public async Task MarkOrderSyncedAsync(string orderId, string ownerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var order = await _connection.Table<PosOrder>().Where(x => x.Id == orderId && x.OwnerId == ownerId).FirstOrDefaultAsync();
        if (order is null) return;
        order.SyncStatus = "Synced";
        await _connection.UpdateAsync(order);
        var bill = await _connection.Table<PosBill>().Where(x => x.OrderId == orderId && x.OwnerId == ownerId).FirstOrDefaultAsync();
        if (bill is not null)
        {
            bill.SyncStatus = "Synced";
            await _connection.UpdateAsync(bill);
        }
    }
    public async Task ApplyRemoteOrderAsync(PosOrder order, IReadOnlyList<PosOrderItem> items, PosBill bill, PosPayment? payment, PosKotTicket kot, string ownerId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await _connection.RunInTransactionAsync(connection =>
        {
            if (connection.Find<PosOrder>(order.Id) is not null) return;
            order.OwnerId = ownerId;
            bill.OwnerId = ownerId;
            kot.OwnerId = ownerId;
            order.SyncStatus = "Synced";
            connection.Insert(order);
            bill.SyncStatus = "Synced";
            connection.Insert(bill);
            foreach (var item in items) connection.Insert(item);
            if (payment is not null) connection.Insert(payment);
            connection.Insert(kot);
        });
    }
    public async Task<IReadOnlyList<PosOrderItem>> GetOrderItemsAsync(string orderId, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken); cancellationToken.ThrowIfCancellationRequested();
        return await _connection.Table<PosOrderItem>().Where(x => x.OrderId == orderId).ToListAsync();
    }
}
