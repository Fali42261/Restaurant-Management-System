USE swapDigitDb;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

/*
  Safe, repeatable auth uniqueness migration for an existing SQL Server swapDigitDb.
  Run after backing up the database. This script does not drop or recreate data.
*/

IF EXISTS
(
    SELECT 1
    FROM dbo.Users
    WHERE IsDeleted = 0
    GROUP BY Email
    HAVING COUNT_BIG(*) > 1
)
    THROW 51101, 'Duplicate active email addresses exist in dbo.Users. Resolve duplicates before creating the unique email index.', 1;
GO

IF EXISTS
(
    SELECT 1
    FROM dbo.Users
    WHERE IsDeleted = 0 AND MobileNumber IS NOT NULL
    GROUP BY LTRIM(RTRIM(MobileNumber))
    HAVING COUNT_BIG(*) > 1
)
    THROW 51102, 'Duplicate active mobile numbers exist in dbo.Users. Resolve duplicates before creating the unique mobile index.', 1;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Users')
      AND name = N'UX_Users_Email_Active'
)
    CREATE UNIQUE INDEX UX_Users_Email_Active
        ON dbo.Users(Email)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Users')
      AND name = N'UX_Users_Mobile_Active'
)
    CREATE UNIQUE INDEX UX_Users_Mobile_Active
        ON dbo.Users(MobileNumber)
        WHERE MobileNumber IS NOT NULL AND IsDeleted = 0;
GO

SELECT
    N'UX_Users_Email_Active' AS IndexName,
    CASE WHEN EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Users')
          AND name = N'UX_Users_Email_Active'
          AND is_unique = 1
    ) THEN N'ENABLED' ELSE N'MISSING' END AS Status
UNION ALL
SELECT
    N'UX_Users_Mobile_Active',
    CASE WHEN EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Users')
          AND name = N'UX_Users_Mobile_Active'
          AND is_unique = 1
    ) THEN N'ENABLED' ELSE N'MISSING' END;
GO
