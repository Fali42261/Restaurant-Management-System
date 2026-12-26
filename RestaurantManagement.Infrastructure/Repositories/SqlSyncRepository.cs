using System.Data;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Application.Sync;

namespace SwapDigit.Infrastructure.Repositories;

public sealed class SqlSyncRepository(IUnitOfWork unitOfWork) : ISyncRepository
{
    public async Task<bool> StoreIfNewAsync(SyncOperation operation, Guid ownerId, CancellationToken cancellationToken = default)
    {
        await using var command = unitOfWork.Connection.CreateCommand();
        command.Transaction = unitOfWork.CurrentTransaction;
        command.CommandText = """
            IF EXISTS (
                SELECT 1 FROM dbo.SyncInbox WITH (UPDLOCK, HOLDLOCK)
                WHERE DeviceId = @DeviceId AND OperationId = @OperationId
            )
                SELECT CAST(0 AS bit);
            ELSE
            BEGIN
                INSERT INTO dbo.SyncInbox
                    (OperationId, OwnerId, DeviceId, EntityType, EntityId, Operation, PayloadJson, OccurredAtUtc, ReceivedAtUtc)
                VALUES
                    (@OperationId, @OwnerId, @DeviceId, @EntityType, @EntityId, @Operation, @PayloadJson, @OccurredAtUtc, SYSUTCDATETIME());
                SELECT CAST(1 AS bit);
            END
            """;

        AddParameter(command, "@OperationId", DbType.Guid, operation.OperationId);
        AddParameter(command, "@OwnerId", DbType.Guid, ownerId);
        AddParameter(command, "@DeviceId", DbType.String, operation.DeviceId, 100);
        AddParameter(command, "@EntityType", DbType.String, operation.EntityType, 100);
        AddParameter(command, "@EntityId", DbType.String, operation.EntityId, 100);
        AddParameter(command, "@Operation", DbType.String, operation.Operation, 50);
        AddParameter(command, "@PayloadJson", DbType.String, operation.Payload.GetRawText(), -1);
        AddParameter(command, "@OccurredAtUtc", DbType.DateTimeOffset, operation.OccurredAtUtc);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToBoolean(result);
    }


    public async Task ApplyPosOrderAsync(SyncOperation operation, Guid ownerId, CancellationToken cancellationToken = default)
    {
        if (operation.Payload.ValueKind != System.Text.Json.JsonValueKind.Object ||
            !operation.Payload.TryGetProperty("order", out var order) ||
            !operation.Payload.TryGetProperty("items", out var items) ||
            items.ValueKind != System.Text.Json.JsonValueKind.Array)
            throw new ArgumentException("A POS order payload must contain an order object and items array.");

        var orderId = order.TryGetProperty("id", out var id) ? id.GetString() : null;
        if (string.IsNullOrWhiteSpace(orderId) || orderId.Length > 32)
            throw new ArgumentException("The POS order identifier is invalid.");

        await using var command = unitOfWork.Connection.CreateCommand();
        command.Transaction = unitOfWork.CurrentTransaction;
        command.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.PosOrders WHERE OwnerId = @OwnerId AND LocalOrderId = @LocalOrderId)
            BEGIN
                INSERT dbo.PosOrders
                    (OwnerId, LocalOrderId, OrderNumber, OrderType, TableId, CustomerName,
                     Status, SubtotalMinor, TaxMinor, DiscountMinor, TotalMinor, Currency, CreatedUtc)
                SELECT @OwnerId, @LocalOrderId,
                    JSON_VALUE(@Payload, '$.order.orderNumber'),
                    JSON_VALUE(@Payload, '$.order.orderType'),
                    JSON_VALUE(@Payload, '$.order.tableId'),
                    JSON_VALUE(@Payload, '$.order.customerName'),
                    COALESCE(JSON_VALUE(@Payload, '$.order.status'), N'Placed'),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.order.subtotalMinor')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.order.taxMinor')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.order.discountMinor')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.order.totalMinor')),
                    COALESCE(JSON_VALUE(@Payload, '$.order.currency'), N'INR'),
                    TRY_CONVERT(DATETIME2(7), JSON_VALUE(@Payload, '$.order.createdUtc'), 127);


                INSERT dbo.PosBills
                    (OwnerId, LocalBillId, LocalOrderId, BillNumber, SubtotalMinor, TaxMinor, DiscountMinor, TotalMinor, Status, CreatedUtc)
                SELECT @OwnerId, JSON_VALUE(@Payload, '$.bill.id'), @LocalOrderId,
                    JSON_VALUE(@Payload, '$.bill.billNumber'),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.bill.subtotalMinor')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.bill.taxMinor')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.bill.discountMinor')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.bill.totalMinor')),
                    COALESCE(JSON_VALUE(@Payload, '$.bill.status'), N'Issued'),
                    TRY_CONVERT(DATETIME2(7), JSON_VALUE(@Payload, '$.bill.createdUtc'), 127);

                INSERT dbo.PosOrderItems
                    (OwnerId, LocalItemId, LocalOrderId, MenuItemId, Name, FoodType, Quantity,
                     UnitPriceMinor, LineTotalMinor, Variant, AddOnsJson, Notes)
                SELECT @OwnerId, JSON_VALUE(value, '$.id'), @LocalOrderId,
                    JSON_VALUE(value, '$.menuItemId'), JSON_VALUE(value, '$.name'),
                    JSON_VALUE(value, '$.foodType'), TRY_CONVERT(INT, JSON_VALUE(value, '$.quantity')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(value, '$.unitPriceMinor')),
                    TRY_CONVERT(BIGINT, JSON_VALUE(value, '$.lineTotalMinor')),
                    JSON_VALUE(value, '$.variant'), JSON_VALUE(value, '$.addOnsJson'), JSON_VALUE(value, '$.notes')
                FROM OPENJSON(@Payload, '$.items');

                IF JSON_QUERY(@Payload, '$.payment') IS NOT NULL
                    INSERT dbo.PosPayments
                        (OwnerId, LocalPaymentId, LocalOrderId, Method, AmountMinor, Status, IdempotencyKey, CreatedUtc)
                    SELECT @OwnerId, JSON_VALUE(@Payload, '$.payment.id'), @LocalOrderId,
                        JSON_VALUE(@Payload, '$.payment.method'),
                        TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.payment.amountMinor')),
                        JSON_VALUE(@Payload, '$.payment.status'),
                        JSON_VALUE(@Payload, '$.payment.idempotencyKey'),
                        TRY_CONVERT(DATETIME2(7), JSON_VALUE(@Payload, '$.payment.createdUtc'), 127);

                INSERT dbo.PosKotTickets
                    (OwnerId, LocalKotId, LocalOrderId, TicketNumber, KitchenStation, Status, CreatedUtc, UpdatedAtUtc)
                SELECT @OwnerId, JSON_VALUE(@Payload, '$.kot.id'), @LocalOrderId,
                    JSON_VALUE(@Payload, '$.kot.ticketNumber'),
                    COALESCE(JSON_VALUE(@Payload, '$.kot.kitchenStation'), N'Main'),
                    COALESCE(JSON_VALUE(@Payload, '$.kot.status'), N'Pending'),
                    TRY_CONVERT(DATETIME2(7), JSON_VALUE(@Payload, '$.kot.createdUtc'), 127),
                    TRY_CONVERT(DATETIME2(7), JSON_VALUE(@Payload, '$.kot.updatedUtc'), 127);
            END
            """;
        AddParameter(command, "@OwnerId", DbType.Guid, ownerId);
        AddParameter(command, "@LocalOrderId", DbType.String, orderId, 32);
        AddParameter(command, "@Payload", DbType.String, operation.Payload.GetRawText(), -1);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }



    public async Task ApplyKotStatusAsync(SyncOperation operation, Guid ownerId, CancellationToken cancellationToken = default)
    {
        var payload = operation.Payload;
        var kotId = payload.GetProperty("kotId").GetString();
        var status = payload.GetProperty("status").GetString();
        var updatedAtUtc = payload.GetProperty("updatedAtUtc").GetDateTime();
        if (string.IsNullOrWhiteSpace(kotId) || kotId.Length > 32 ||
            status is not ("Pending" or "Preparing" or "Ready" or "Served"))
            throw new ArgumentException("Invalid KOT status update.");

        await using var command = unitOfWork.Connection.CreateCommand();
        command.Transaction = unitOfWork.CurrentTransaction;
        command.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.PosKotTickets WHERE OwnerId = @OwnerId AND LocalKotId = @KotId)
                THROW 50001, 'Kitchen ticket does not exist for this owner.', 1;
            UPDATE dbo.PosKotTickets
            SET Status = @Status, UpdatedAtUtc = @UpdatedAtUtc
            WHERE OwnerId = @OwnerId AND LocalKotId = @KotId
              AND UpdatedAtUtc < @UpdatedAtUtc;
            """;
        AddParameter(command, "@Status", DbType.String, status, 30);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime2, updatedAtUtc);
        AddParameter(command, "@OwnerId", DbType.Guid, ownerId);
        AddParameter(command, "@KotId", DbType.String, kotId, 32);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SyncPullChange>> GetChangesAsync(Guid ownerId, long afterCursor, int take, CancellationToken cancellationToken = default)
    {
        await using var command = unitOfWork.Connection.CreateCommand();
        command.Transaction = unitOfWork.CurrentTransaction;
        command.CommandText = """
            SELECT TOP (@Take) SyncInboxId, OperationId, DeviceId, EntityType, EntityId, Operation, PayloadJson, OccurredAtUtc
            FROM dbo.SyncInbox
            WHERE OwnerId = @OwnerId AND SyncInboxId > @AfterCursor
            ORDER BY SyncInboxId ASC
            """;
        AddParameter(command, "@Take", DbType.Int32, take);
        AddParameter(command, "@OwnerId", DbType.Guid, ownerId);
        AddParameter(command, "@AfterCursor", DbType.Int64, afterCursor);
        var changes = new List<SyncPullChange>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            changes.Add(new SyncPullChange(reader.GetInt64(0), reader.GetGuid(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5),
                System.Text.Json.JsonDocument.Parse(reader.GetString(6)).RootElement.Clone(),
                reader.GetFieldValue<DateTimeOffset>(7)));
        return changes;
    }

    private static void AddParameter(System.Data.Common.DbCommand command, string name, DbType type, object value, int size = 0)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value;
        if (size != 0) parameter.Size = size;
        command.Parameters.Add(parameter);
    }
}
