/*
  SwapDigit DEVAPI2 - Script 006
  Run after scripts 001-005 in SQL Server Management Studio.
  Stores the owner's optional profile image in SwapDigitClone.
*/
USE [SwapDigitClone];
GO

IF COL_LENGTH(N'dbo.OwnerAccounts', N'ProfileImage') IS NULL
BEGIN
    ALTER TABLE dbo.OwnerAccounts ADD ProfileImage VARBINARY(MAX) NULL;
END
GO
