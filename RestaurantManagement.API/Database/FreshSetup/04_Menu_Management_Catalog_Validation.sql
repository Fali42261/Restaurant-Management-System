/*
    Menu Management catalog schema validation
    -----------------------------------------
    This is intentionally a validation-only script. The existing CatalogController
    and dbo.usp_Products_ListPaged already provide category/product CRUD and listing.
    Do not create duplicate tables or stored procedures for Menu Management.

    Expected schema is the active GUID-based catalog schema used by CatalogController
    and Database/Scripts/01_Tables_And_Seed_Data.txt.
*/
SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
    THROW 51040, 'Menu Management requires dbo.Categories. Apply the active catalog schema first.', 1;

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
    THROW 51041, 'Menu Management requires dbo.Products. Apply the active catalog schema first.', 1;

IF COL_LENGTH(N'dbo.Categories', N'Name') IS NULL
    THROW 51042, 'Incompatible dbo.Categories schema: expected column Name. The older FreshSetup scripts use CategoryName and are not compatible with the current CatalogController.', 1;

IF COL_LENGTH(N'dbo.Products', N'Name') IS NULL
    THROW 51043, 'Incompatible dbo.Products schema: expected column Name. The older FreshSetup scripts use ProductName and are not compatible with the current CatalogController.', 1;

IF COL_LENGTH(N'dbo.Products', N'ImageUrl') IS NULL OR COL_LENGTH(N'dbo.Products', N'IsAvailable') IS NULL
    THROW 51044, 'dbo.Products is missing ImageUrl or IsAvailable required by Menu Management.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Categories') AND name = N'CategoryId' AND TYPE_NAME(user_type_id) = N'uniqueidentifier')
    THROW 51045, 'Incompatible dbo.Categories.CategoryId type. Current Catalog API expects UNIQUEIDENTIFIER.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Products') AND name = N'ProductId' AND TYPE_NAME(user_type_id) = N'uniqueidentifier')
    THROW 51046, 'Incompatible dbo.Products.ProductId type. Current Catalog API expects UNIQUEIDENTIFIER.', 1;

IF OBJECT_ID(N'dbo.usp_Products_ListPaged', N'P') IS NULL
    THROW 51047, 'Missing dbo.usp_Products_ListPaged. Apply the existing catalog procedure from Database/Scripts/01_Tables_And_Seed_Data.txt. Do not create a second copy.', 1;

PRINT 'Menu Management catalog schema is compatible. No additional table or stored procedure changes are required.';
GO
