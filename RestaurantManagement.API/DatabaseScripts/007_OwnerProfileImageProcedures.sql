/*
  SwapDigit DEVAPI2 - Script 007
  Run after script 006.
*/
USE [SwapDigitClone];
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_UpdateProfileImage
    @OwnerId UNIQUEIDENTIFIER,
    @ProfileImage VARBINARY(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.OwnerAccounts
    SET ProfileImage = @ProfileImage, UpdatedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND IsActive = 1;
    IF @@ROWCOUNT = 0 THROW 50002, 'The owner account does not exist or is inactive.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_GetByIdentifier @Identifier NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) OwnerId, FullName, Email, NormalizedEmail, MobileNumber,
        NormalizedMobileNumber, PasswordHash, IsActive, ProfileImage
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
        NormalizedMobileNumber, PasswordHash, IsActive, ProfileImage
    FROM dbo.OwnerAccounts
    WHERE OwnerId = @OwnerId;
END
GO
