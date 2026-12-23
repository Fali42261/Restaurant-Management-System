/* Menu Management: persist Veg / Non-Veg for existing databases.
   Safe to run repeatedly. Existing products default to Veg to preserve current behavior. */
IF COL_LENGTH(N'dbo.Products', N'IsVeg') IS NULL
BEGIN
    ALTER TABLE dbo.Products
    ADD IsVeg BIT NOT NULL CONSTRAINT DF_Products_IsVeg DEFAULT(1) WITH VALUES;
END;
GO

IF COL_LENGTH(N'dbo.Products', N'IsVeg') IS NOT NULL
BEGIN
    SELECT COUNT(1) AS TotalProducts,
           SUM(CASE WHEN IsVeg=1 THEN 1 ELSE 0 END) AS VegProducts,
           SUM(CASE WHEN IsVeg=0 THEN 1 ELSE 0 END) AS NonVegProducts
    FROM dbo.Products
    WHERE IsDeleted=0;
END;
GO
