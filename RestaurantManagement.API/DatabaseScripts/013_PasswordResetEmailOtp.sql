/*
  SwapDigit DEVAPI2 - Script 013
  Persistent OTP challenges for secure email-based password recovery.
  Run after scripts 001-012 in SSMS against SwapDigitClone.
*/
USE [SwapDigitClone];
GO

IF OBJECT_ID(N'dbo.OwnerPasswordResetChallenges', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OwnerPasswordResetChallenges
    (
        OwnerId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OwnerPasswordResetChallenges PRIMARY KEY,
        OtpHash CHAR(64) NOT NULL,
        OtpExpiresAtUtc DATETIME2(7) NOT NULL,
        Attempts INT NOT NULL CONSTRAINT DF_OwnerPasswordResetChallenges_Attempts DEFAULT (0),
        LastSentAtUtc DATETIME2(7) NOT NULL,
        ResetTokenHash CHAR(64) NULL,
        ResetTokenExpiresAtUtc DATETIME2(7) NULL,
        CONSTRAINT FK_OwnerPasswordResetChallenges_OwnerAccounts FOREIGN KEY (OwnerId)
            REFERENCES dbo.OwnerAccounts(OwnerId) ON DELETE CASCADE
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_CreatePasswordResetOtp
    @NormalizedEmail NVARCHAR(256),
    @OtpHash CHAR(64),
    @OtpExpiresAtUtc DATETIMEOFFSET(7),
    @NowUtc DATETIMEOFFSET(7)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnerId UNIQUEIDENTIFIER;
    BEGIN TRANSACTION;
    SELECT @OwnerId = OwnerId
    FROM dbo.OwnerAccounts WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedEmail = UPPER(LTRIM(RTRIM(@NormalizedEmail))) AND IsActive = 1;

    IF @OwnerId IS NULL
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.OwnerPasswordResetChallenges
               WHERE OwnerId = @OwnerId AND LastSentAtUtc > DATEADD(SECOND, -60, CONVERT(DATETIME2(7), @NowUtc AT TIME ZONE 'UTC')))
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.OwnerPasswordResetChallenges WHERE OwnerId = @OwnerId)
        UPDATE dbo.OwnerPasswordResetChallenges
        SET OtpHash = @OtpHash,
            OtpExpiresAtUtc = CONVERT(DATETIME2(7), @OtpExpiresAtUtc AT TIME ZONE 'UTC'),
            Attempts = 0,
            LastSentAtUtc = CONVERT(DATETIME2(7), @NowUtc AT TIME ZONE 'UTC'),
            ResetTokenHash = NULL,
            ResetTokenExpiresAtUtc = NULL
        WHERE OwnerId = @OwnerId;
    ELSE
        INSERT INTO dbo.OwnerPasswordResetChallenges
            (OwnerId, OtpHash, OtpExpiresAtUtc, Attempts, LastSentAtUtc)
        VALUES
            (@OwnerId, @OtpHash, CONVERT(DATETIME2(7), @OtpExpiresAtUtc AT TIME ZONE 'UTC'),
             0, CONVERT(DATETIME2(7), @NowUtc AT TIME ZONE 'UTC'));

    SELECT OwnerId, FullName, Email, NormalizedEmail, MobileNumber,
           NormalizedMobileNumber, PasswordHash, IsActive, TokenVersion
    FROM dbo.OwnerAccounts WHERE OwnerId = @OwnerId;
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_VerifyPasswordResetOtp
    @NormalizedEmail NVARCHAR(256),
    @OtpHash CHAR(64),
    @ResetTokenHash CHAR(64),
    @NowUtc DATETIMEOFFSET(7),
    @ResetTokenExpiresAtUtc DATETIMEOFFSET(7)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @OwnerId UNIQUEIDENTIFIER;
    SELECT @OwnerId = OwnerId FROM dbo.OwnerAccounts
    WHERE NormalizedEmail = UPPER(LTRIM(RTRIM(@NormalizedEmail))) AND IsActive = 1;

    IF @OwnerId IS NULL RETURN;
    UPDATE dbo.OwnerPasswordResetChallenges
    SET Attempts = Attempts + 1
    WHERE OwnerId = @OwnerId AND Attempts < 5
      AND OtpExpiresAtUtc > CONVERT(DATETIME2(7), @NowUtc AT TIME ZONE 'UTC')
      AND OtpHash <> @OtpHash
      AND ResetTokenHash IS NULL;

    UPDATE dbo.OwnerPasswordResetChallenges
    SET ResetTokenHash = @ResetTokenHash,
        ResetTokenExpiresAtUtc = CONVERT(DATETIME2(7), @ResetTokenExpiresAtUtc AT TIME ZONE 'UTC')
    WHERE OwnerId = @OwnerId AND Attempts < 5
      AND OtpExpiresAtUtc > CONVERT(DATETIME2(7), @NowUtc AT TIME ZONE 'UTC')
      AND OtpHash = @OtpHash
      AND ResetTokenHash IS NULL;

    SELECT CAST(CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS BIT) AS IsVerified;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_CompletePasswordReset
    @NormalizedEmail NVARCHAR(256),
    @ResetTokenHash CHAR(64),
    @PasswordHash NVARCHAR(500),
    @NowUtc DATETIMEOFFSET(7)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnerId UNIQUEIDENTIFIER;
    BEGIN TRANSACTION;
    SELECT @OwnerId = oa.OwnerId
    FROM dbo.OwnerAccounts oa WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN dbo.OwnerPasswordResetChallenges c ON c.OwnerId = oa.OwnerId
    WHERE oa.NormalizedEmail = UPPER(LTRIM(RTRIM(@NormalizedEmail)))
      AND oa.IsActive = 1
      AND c.ResetTokenHash = @ResetTokenHash
      AND c.ResetTokenExpiresAtUtc > CONVERT(DATETIME2(7), @NowUtc AT TIME ZONE 'UTC');

    IF @OwnerId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT CAST(0 AS BIT) AS IsReset;
        RETURN;
    END;

    UPDATE dbo.OwnerAccounts
    SET PasswordHash = @PasswordHash,
        TokenVersion = TokenVersion + 1,
        UpdatedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND IsActive = 1;

    UPDATE dbo.OwnerRefreshTokens
    SET RevokedAtUtc = SYSUTCDATETIME()
    WHERE OwnerId = @OwnerId AND RevokedAtUtc IS NULL;

    DELETE FROM dbo.OwnerPasswordResetChallenges WHERE OwnerId = @OwnerId;
    COMMIT TRANSACTION;
    SELECT CAST(1 AS BIT) AS IsReset;
END
GO
