/*
    Existing database migration: enforce unique active restaurant names.
    Existing duplicates are reported and must be renamed by the owner before
    this migration can create the unique index. No records are deleted/renamed.
*/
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

IF EXISTS
(
    SELECT 1
    FROM dbo.Restaurants
    WHERE IsDeleted = 0
    GROUP BY LOWER(LTRIM(RTRIM(RestaurantName)))
    HAVING COUNT_BIG(*) > 1
)
BEGIN
    SELECT
        LOWER(LTRIM(RTRIM(RestaurantName))) AS DuplicateRestaurantName,
        COUNT_BIG(*) AS DuplicateCount,
        STRING_AGG(CONVERT(NVARCHAR(20), RestaurantId), N', ') AS RestaurantIds
    FROM dbo.Restaurants
    WHERE IsDeleted = 0
    GROUP BY LOWER(LTRIM(RTRIM(RestaurantName)))
    HAVING COUNT_BIG(*) > 1;

    ;THROW 51103, 'Duplicate active restaurant names exist. Rename the listed restaurants, then rerun this migration.', 1;
END;
GO

IF COL_LENGTH(N'dbo.Restaurants', N'RestaurantNameNormalized') IS NULL
BEGIN
    ALTER TABLE dbo.Restaurants
    ADD RestaurantNameNormalized AS LOWER(LTRIM(RTRIM(RestaurantName))) PERSISTED;
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Restaurants')
      AND name = N'UX_Restaurants_Name_Active'
)
BEGIN
    CREATE UNIQUE INDEX UX_Restaurants_Name_Active
        ON dbo.Restaurants(RestaurantNameNormalized)
        WHERE IsDeleted = 0;
END;
GO

SELECT N'UX_Restaurants_Name_Active' AS IndexName,
       CASE WHEN EXISTS
       (
           SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID(N'dbo.Restaurants')
             AND name = N'UX_Restaurants_Name_Active'
             AND is_unique = 1
       ) THEN N'ENABLED' ELSE N'MISSING' END AS Status;
GO
