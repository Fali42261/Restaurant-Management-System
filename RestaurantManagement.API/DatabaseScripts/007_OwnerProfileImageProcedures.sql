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
