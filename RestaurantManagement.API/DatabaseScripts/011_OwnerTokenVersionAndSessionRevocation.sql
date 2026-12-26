/*
  SwapDigit DEVAPI2 - Script 011
  Adds server-side session versioning. Password change and logout revoke all
  previously issued JWTs for the owner.
  Run after scripts 001-010.
*/
USE [SwapDigitClone];
GO

IF COL_LENGTH(N'dbo.OwnerAccounts', N'TokenVersion') IS NULL
BEGIN
    ALTER TABLE dbo.OwnerAccounts
        ADD TokenVersion INT NOT NULL
            CONSTRAINT DF_OwnerAccounts_TokenVersion DEFAULT (0);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_GetByIdentifier @Identifier NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) OwnerId, FullName, Email, NormalizedEmail, MobileNumber,
        NormalizedMobileNumber, PasswordHash, IsActive, TokenVersion
    FROM dbo.OwnerAccounts
    WHERE NormalizedEmail = UPPER(LTRIM(RTRIM(@Identifier)))
       OR NormalizedMobileNumber = @Identifier;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_GetById @OwnerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) OwnerId, FullName, Email, NormalizedEmail, MobileNumber,
        NormalizedMobileNumber, PasswordHash, IsActive, TokenVersion
    FROM dbo.OwnerAccounts
    WHERE OwnerId = @OwnerId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_UpdatePassword
    @OwnerId UNIQUEIDENTIFIER,
    @PasswordHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.OwnerAccounts
    SET PasswordHash = @PasswordHash,
        TokenVersion = TokenVersion + 1,
        UpdatedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND IsActive = 1;
    IF @@ROWCOUNT = 0 THROW 50002, 'The owner account does not exist or is inactive.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_RevokeSessions
    @OwnerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.OwnerAccounts
    SET TokenVersion = TokenVersion + 1,
        UpdatedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND IsActive = 1;
    IF @@ROWCOUNT = 0 THROW 50002, 'The owner account does not exist or is inactive.', 1;
END
GO
