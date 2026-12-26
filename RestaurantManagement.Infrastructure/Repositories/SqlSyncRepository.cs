using System.Data;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Application.Sync;

namespace SwapDigit.Infrastructure.Repositories;

public sealed class SqlSyncRepository(IUnitOfWork unitOfWork) : ISyncRepository
{
    public async Task<bool> StoreIfNewAsync(SyncOperation operation, CancellationToken cancellationToken = default)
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
                    (OperationId, DeviceId, EntityType, EntityId, Operation, PayloadJson, OccurredAtUtc, ReceivedAtUtc)
                VALUES
                    (@OperationId, @DeviceId, @EntityType, @EntityId, @Operation, @PayloadJson, @OccurredAtUtc, SYSUTCDATETIME());
                SELECT CAST(1 AS bit);
            END
            """;

        AddParameter(command, "@OperationId", DbType.Guid, operation.OperationId);
        AddParameter(command, "@DeviceId", DbType.String, operation.DeviceId, 100);
        AddParameter(command, "@EntityType", DbType.String, operation.EntityType, 100);
        AddParameter(command, "@EntityId", DbType.String, operation.EntityId, 100);
        AddParameter(command, "@Operation", DbType.String, operation.Operation, 50);
        AddParameter(command, "@PayloadJson", DbType.String, operation.Payload.GetRawText(), -1);
        AddParameter(command, "@OccurredAtUtc", DbType.DateTimeOffset, operation.OccurredAtUtc);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToBoolean(result);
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
