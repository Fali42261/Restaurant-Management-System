/*
  SwapDigit DEVAPI2 - Script 008
  Run after scripts 001-004 and 006-007.
  Adds the original local Outbox operation name to each central inbox record.
*/
USE [SwapDigitClone];
GO

IF COL_LENGTH(N'dbo.SyncInbox', N'Operation') IS NULL
BEGIN
    ALTER TABLE dbo.SyncInbox
        ADD Operation NVARCHAR(50) NOT NULL
            CONSTRAINT DF_SyncInbox_Operation DEFAULT (N'Legacy');
END;
GO
