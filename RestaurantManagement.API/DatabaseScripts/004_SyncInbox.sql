/*
  SwapDigit DEVAPI2 - Script 004
  Run after scripts 001-003.
*/
USE [SwapDigitClone];
GO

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
        ReceivedAtUtc DATETIMEOFFSET(7) NOT NULL CONSTRAINT DF_SyncInbox_ReceivedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SyncInbox_Device_Operation UNIQUE (DeviceId, OperationId),
        CONSTRAINT CK_SyncInbox_PayloadJson CHECK (ISJSON(PayloadJson) = 1)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SyncInbox_Entity' AND object_id = OBJECT_ID(N'dbo.SyncInbox'))
    CREATE INDEX IX_SyncInbox_Entity ON dbo.SyncInbox(EntityType, EntityId, ReceivedAtUtc);
GO
