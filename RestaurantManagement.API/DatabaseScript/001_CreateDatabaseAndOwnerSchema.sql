/*
  SwapDigit DEVAPI2 - Script 001
  Run this script in SQL Server Management Studio.
*/
IF DB_ID(N'SwapDigitClone') IS NULL
BEGIN
    CREATE DATABASE [SwapDigitClone];
END
GO

USE [SwapDigitClone];
GO

IF OBJECT_ID(N'dbo.OwnerAccounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OwnerAccounts
    (
        OwnerId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OwnerAccounts PRIMARY KEY,
        FullName NVARCHAR(150) NOT NULL,
        Email NVARCHAR(256) NOT NULL,
        NormalizedEmail NVARCHAR(256) NOT NULL,
        MobileNumber NVARCHAR(20) NOT NULL,
        NormalizedMobileNumber NVARCHAR(15) NOT NULL,
        PasswordHash NVARCHAR(500) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_OwnerAccounts_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OwnerAccounts_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(7) NULL
    );
END
GO
