/*
  SwapDigit DEVAPI2 - Script 013
  Owner-scoped settings document. Safe to run more than once.
*/
USE [SwapDigitClone];
GO

IF OBJECT_ID(N'dbo.OwnerSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OwnerSettings
    (
        OwnerId UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT PK_OwnerSettings PRIMARY KEY,
        SettingsJson NVARCHAR(MAX) NOT NULL,
        UpdatedAtUtc DATETIME2(7) NOT NULL
            CONSTRAINT DF_OwnerSettings_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_OwnerSettings_OwnerAccounts
            FOREIGN KEY (OwnerId) REFERENCES dbo.OwnerAccounts(OwnerId),
        CONSTRAINT CK_OwnerSettings_Json CHECK (ISJSON(SettingsJson) = 1)
    );
END
GO

PRINT 'Script 013 completed: owner-scoped settings storage is ready.';
GO
