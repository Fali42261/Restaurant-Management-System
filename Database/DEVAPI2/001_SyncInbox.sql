/*
    SwapDigit DEVAPI2 - Offline sync inbox
    Apply once to the target SQL Server database before enabling POST /api/sync/push.
    Operations are idempotent per device and operation ID. Business-domain application
    is intentionally handled by later module-specific handlers.
*/
IF OBJECT_ID(N'dbo.SyncInbox', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SyncInbox
    (
        SyncInboxId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SyncInbox PRIMARY KEY,
        OperationId UNIQUEIDENTIFIER NOT NULL,
        DeviceId NVARCHAR(100) NOT NULL,
        EntityType NVARCHAR(100) NOT NULL,
        EntityId NVARCHAR(100) NOT NULL,
        PayloadJson NVARCHAR(MAX) NOT NULL,
        OccurredAtUtc DATETIMEOFFSET(7) NOT NULL,
        ReceivedAtUtc DATETIMEOFFSET(7) NOT NULL
            CONSTRAINT DF_SyncInbox_ReceivedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SyncInbox_Device_Operation UNIQUE (DeviceId, OperationId),
        CONSTRAINT CK_SyncInbox_PayloadJson CHECK (ISJSON(PayloadJson) = 1)
    );

    CREATE INDEX IX_SyncInbox_Entity
        ON dbo.SyncInbox (EntityType, EntityId, ReceivedAtUtc);
END;
