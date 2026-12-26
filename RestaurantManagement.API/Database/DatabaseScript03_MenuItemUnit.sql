/*
    swapDigitDb - Menu item unit migration
    Branch: DevApi

    Adds the serving / selling unit used by Menu Management:
      1 Cup, 500 ML, 1 KG, 1 Piece, etc.

    Safe to run more than once. Existing products and their data are preserved.
    Existing products receive the default unit "1 Piece".
*/
USE [swapDigitDb];
GO

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
    THROW 51101, 'dbo.Products does not exist. Run the approved base database script first.', 1;
GO

IF COL_LENGTH(N'dbo.Products', N'Unit') IS NULL
BEGIN
    ALTER TABLE dbo.Products
        ADD Unit NVARCHAR(40) NOT NULL
            CONSTRAINT DF_Products_Unit DEFAULT (N'1 Piece') WITH VALUES;
END;
GO

IF COL_LENGTH(N'dbo.Products', N'Unit') IS NULL
    THROW 51102, 'Menu item Unit column migration did not complete.', 1;
GO

SELECT N'Menu item Unit column is ready.' AS MigrationStatus;
GO
