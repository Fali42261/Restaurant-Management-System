/*
  SwapDigit DEVAPI2 - Script 002
  Run after script 001.
*/
USE [SwapDigitClone];
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OwnerAccounts_NormalizedEmail' AND object_id = OBJECT_ID(N'dbo.OwnerAccounts'))
    CREATE UNIQUE INDEX UX_OwnerAccounts_NormalizedEmail ON dbo.OwnerAccounts(NormalizedEmail);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OwnerAccounts_NormalizedMobileNumber' AND object_id = OBJECT_ID(N'dbo.OwnerAccounts'))
    CREATE UNIQUE INDEX UX_OwnerAccounts_NormalizedMobileNumber ON dbo.OwnerAccounts(NormalizedMobileNumber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OwnerAccounts_IsActive' AND object_id = OBJECT_ID(N'dbo.OwnerAccounts'))
    CREATE INDEX IX_OwnerAccounts_IsActive ON dbo.OwnerAccounts(IsActive) INCLUDE(FullName, Email, MobileNumber);
GO
