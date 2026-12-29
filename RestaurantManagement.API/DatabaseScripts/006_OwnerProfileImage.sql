/*
  SwapDigit DEVAPI2 - Script 006
  Owner profile-image metadata migration.
  Run after 001-004 and before 007.
  Stores a URL/reference and MIME type only; image bytes remain in external
  storage. This script is safe to run more than once.
*/
USE [SwapDigitClone];
GO

IF OBJECT_ID(N'dbo.OwnerAccounts', N'U') IS NULL
BEGIN
    THROW 50006, 'dbo.OwnerAccounts does not exist. Run script 001 before script 006.', 1;
END
GO

IF COL_LENGTH(N'dbo.OwnerAccounts', N'ProfileImageUrl') IS NULL
BEGIN
    ALTER TABLE dbo.OwnerAccounts
        ADD ProfileImageUrl NVARCHAR(2048) NULL;
END
GO

IF COL_LENGTH(N'dbo.OwnerAccounts', N'ProfileImageContentType') IS NULL
BEGIN
    ALTER TABLE dbo.OwnerAccounts
        ADD ProfileImageContentType NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH(N'dbo.OwnerAccounts', N'ProfileImageUpdatedAtUtc') IS NULL
BEGIN
    ALTER TABLE dbo.OwnerAccounts
        ADD ProfileImageUpdatedAtUtc DATETIME2(7) NULL;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_OwnerAccounts_ProfileImageContentType'
      AND parent_object_id = OBJECT_ID(N'dbo.OwnerAccounts')
)
BEGIN
    ALTER TABLE dbo.OwnerAccounts
        ADD CONSTRAINT CK_OwnerAccounts_ProfileImageContentType
        CHECK
        (
            ProfileImageContentType IS NULL
            OR ProfileImageContentType IN
            (
                N'image/jpeg',
                N'image/png',
                N'image/webp',
                N'image/gif'
            )
        );
END
GO

PRINT 'Script 006 completed: owner profile-image metadata is ready.';
GO
