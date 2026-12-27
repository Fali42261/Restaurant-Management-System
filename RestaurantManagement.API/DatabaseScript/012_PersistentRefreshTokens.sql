/*
  SwapDigit DEVAPI2 - Script 012
  Persistent, rotating refresh tokens for long-lived sign-in.
  Run after scripts 001-011 in SSMS against SwapDigitClone.
  Safe to re-run.
*/
USE [SwapDigitClone];
GO

IF OBJECT_ID(N'dbo.OwnerRefreshTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OwnerRefreshTokens
    (
        RefreshTokenId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OwnerRefreshTokens PRIMARY KEY,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        TokenHash CHAR(64) NOT NULL,
        CreatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OwnerRefreshTokens_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        ExpiresAtUtc DATETIME2(7) NOT NULL,
        RevokedAtUtc DATETIME2(7) NULL,
        ReplacedByTokenHash CHAR(64) NULL,
        CONSTRAINT FK_OwnerRefreshTokens_OwnerAccounts FOREIGN KEY (OwnerId)
            REFERENCES dbo.OwnerAccounts(OwnerId)
    );
    CREATE UNIQUE INDEX UX_OwnerRefreshTokens_TokenHash ON dbo.OwnerRefreshTokens(TokenHash);
    CREATE INDEX IX_OwnerRefreshTokens_OwnerId_Active
        ON dbo.OwnerRefreshTokens(OwnerId, ExpiresAtUtc) INCLUDE (RevokedAtUtc);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_CreateRefreshToken
    @OwnerId UNIQUEIDENTIFIER,
    @TokenHash CHAR(64),
    @ExpiresAtUtc DATETIMEOFFSET(7)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.OwnerAccounts WHERE OwnerId = @OwnerId AND IsActive = 1)
        THROW 50003, 'Owner account is inactive or unavailable.', 1;

    INSERT INTO dbo.OwnerRefreshTokens(OwnerId, TokenHash, ExpiresAtUtc)
    VALUES(@OwnerId, @TokenHash, CONVERT(DATETIME2(7), @ExpiresAtUtc AT TIME ZONE 'UTC'));
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_RotateRefreshToken
    @CurrentTokenHash CHAR(64),
    @ReplacementTokenHash CHAR(64),
    @ReplacementExpiresAtUtc DATETIMEOFFSET(7)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnerId UNIQUEIDENTIFIER;

    BEGIN TRANSACTION;
    SELECT @OwnerId = rt.OwnerId
    FROM dbo.OwnerRefreshTokens rt WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN dbo.OwnerAccounts oa ON oa.OwnerId = rt.OwnerId AND oa.IsActive = 1
    WHERE rt.TokenHash = @CurrentTokenHash
      AND rt.RevokedAtUtc IS NULL
      AND rt.ExpiresAtUtc > SYSUTCDATETIME();

    IF @OwnerId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        RETURN;
    END;

    UPDATE dbo.OwnerRefreshTokens
    SET RevokedAtUtc = SYSUTCDATETIME(),
        ReplacedByTokenHash = @ReplacementTokenHash
    WHERE TokenHash = @CurrentTokenHash AND RevokedAtUtc IS NULL;

    IF @@ROWCOUNT <> 1
    BEGIN
        ROLLBACK TRANSACTION;
        RETURN;
    END;

    INSERT INTO dbo.OwnerRefreshTokens(OwnerId, TokenHash, ExpiresAtUtc)
    VALUES(@OwnerId, @ReplacementTokenHash,
        CONVERT(DATETIME2(7), @ReplacementExpiresAtUtc AT TIME ZONE 'UTC'));

    SELECT OwnerId, FullName, Email, NormalizedEmail, MobileNumber,
        NormalizedMobileNumber, PasswordHash, IsActive, TokenVersion
    FROM dbo.OwnerAccounts
    WHERE OwnerId = @OwnerId AND IsActive = 1;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_UpdatePassword
    @OwnerId UNIQUEIDENTIFIER,
    @PasswordHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    UPDATE dbo.OwnerAccounts
    SET PasswordHash = @PasswordHash,
        TokenVersion = TokenVersion + 1,
        UpdatedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND IsActive = 1;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50002, 'The owner account does not exist or is inactive.', 1;
    END;
    UPDATE dbo.OwnerRefreshTokens SET RevokedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND RevokedAtUtc IS NULL;
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Owner_RevokeSessions
    @OwnerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    UPDATE dbo.OwnerAccounts
    SET TokenVersion = TokenVersion + 1,
        UpdatedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND IsActive = 1;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50002, 'The owner account does not exist or is inactive.', 1;
    END;
    UPDATE dbo.OwnerRefreshTokens SET RevokedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND RevokedAtUtc IS NULL;
    COMMIT TRANSACTION;
END
GO
