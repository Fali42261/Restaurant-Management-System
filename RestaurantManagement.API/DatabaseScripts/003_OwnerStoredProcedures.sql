/*
  SwapDigit DEVAPI2 - Script 003
  Run after scripts 001 and 002.
*/
USE [SwapDigitClone];
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_Register
    @OwnerId UNIQUEIDENTIFIER,
    @FullName NVARCHAR(150),
    @Email NVARCHAR(256),
    @NormalizedEmail NVARCHAR(256),
    @MobileNumber NVARCHAR(20),
    @NormalizedMobileNumber NVARCHAR(15),
    @PasswordHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF EXISTS (SELECT 1 FROM dbo.OwnerAccounts WHERE NormalizedEmail = @NormalizedEmail OR NormalizedMobileNumber = @NormalizedMobileNumber)
        THROW 50001, 'An owner account with this email or mobile number already exists.', 1;
    INSERT INTO dbo.OwnerAccounts(OwnerId, FullName, Email, NormalizedEmail, MobileNumber, NormalizedMobileNumber, PasswordHash)
    VALUES(@OwnerId, @FullName, @Email, @NormalizedEmail, @MobileNumber, @NormalizedMobileNumber, @PasswordHash);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_GetByIdentifier @Identifier NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) OwnerId, FullName, Email, NormalizedEmail, MobileNumber, NormalizedMobileNumber, PasswordHash, IsActive
    FROM dbo.OwnerAccounts
    WHERE NormalizedEmail = UPPER(LTRIM(RTRIM(@Identifier))) OR NormalizedMobileNumber = @Identifier;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_GetById @OwnerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) OwnerId, FullName, Email, NormalizedEmail, MobileNumber, NormalizedMobileNumber, PasswordHash, IsActive
    FROM dbo.OwnerAccounts WHERE OwnerId = @OwnerId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_UpdatePassword
    @OwnerId UNIQUEIDENTIFIER,
    @PasswordHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.OwnerAccounts SET PasswordHash = @PasswordHash, UpdatedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND IsActive = 1;
    IF @@ROWCOUNT = 0 THROW 50002, 'The owner account does not exist or is inactive.', 1;
END
GO
