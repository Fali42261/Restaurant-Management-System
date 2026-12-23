/*
    Menu Management catalog schema validation
    -----------------------------------------
    Matches the active INT schema used by CatalogController and
    Database/Scripts/00_Complete_INT_Database_Alignment.sql.
    Validation only: this script does not create, drop, or alter objects.
*/
SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
    THROW 51040, 'Menu Management requires dbo.Categories. Apply the active INT database alignment script first.', 1;

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
    THROW 51041, 'Menu Management requires dbo.Products. Apply the active INT database alignment script first.', 1;

IF COL_LENGTH(N'dbo.Categories', N'CategoryName') IS NULL
    THROW 51042, 'Incompatible dbo.Categories schema: expected CategoryName for the active INT catalog API.', 1;

IF COL_LENGTH(N'dbo.Products', N'ProductName') IS NULL
    THROW 51043, 'Incompatible dbo.Products schema: expected ProductName for the active INT catalog API.', 1;

IF COL_LENGTH(N'dbo.Products', N'ImageUrl') IS NULL OR COL_LENGTH(N'dbo.Products', N'IsAvailable') IS NULL
    THROW 51044, 'dbo.Products is missing ImageUrl or IsAvailable required by Menu Management.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Categories') AND name = N'CategoryId' AND TYPE_NAME(user_type_id) = N'int')
    THROW 51045, 'Incompatible dbo.Categories.CategoryId type. Current Catalog API expects INT.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Products') AND name = N'ProductId' AND TYPE_NAME(user_type_id) = N'int')
    THROW 51046, 'Incompatible dbo.Products.ProductId type. Current Catalog API expects INT.', 1;

IF COL_LENGTH(N'dbo.Products', N'IsVeg') IS NULL
    THROW 51048, 'dbo.Products is missing IsVeg. Re-run 00_Complete_INT_Database_Alignment.sql to apply the safe additive migration.', 1;

PRINT 'Menu Management INT catalog schema is compatible.';
GO
