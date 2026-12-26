/*
  SwapDigit DEVAPI2 - Script 010
  Adds last-write-wins timestamp for kitchen ticket state sync.
  Run after scripts 001-009.
*/
USE [SwapDigitClone];
GO

IF COL_LENGTH(N'dbo.PosKotTickets', N'UpdatedAtUtc') IS NULL
BEGIN
    ALTER TABLE dbo.PosKotTickets
        ADD UpdatedAtUtc DATETIME2(7) NOT NULL
            CONSTRAINT DF_PosKotTickets_UpdatedAtUtc DEFAULT (SYSUTCDATETIME());
END;
GO
