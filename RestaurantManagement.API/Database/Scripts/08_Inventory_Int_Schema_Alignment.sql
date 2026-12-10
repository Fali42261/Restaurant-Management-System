/*
  swapDigitDb - Store/Godown INT schema alignment
  Run against the existing INT-based swapDigitDb after FreshSetup table phase.
  NON-DESTRUCTIVE: does not drop, recreate, rename, or truncate tables and does not delete data.
  Reuses dbo.InventoryItems and dbo.StockMovements.
*/
USE swapDigitDb;
GO

IF OBJECT_ID(N'dbo.InventoryItems', N'U') IS NULL OR OBJECT_ID(N'dbo.StockMovements', N'U') IS NULL
    THROW 51010, 'Inventory base tables are missing. Apply the approved INT FreshSetup table phase first.', 1;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns c
    WHERE c.object_id=OBJECT_ID(N'dbo.InventoryItems')
      AND c.name=N'InventoryItemId' AND c.system_type_id=56 AND c.is_identity=1
)
    THROW 51011, 'Expected INT IDENTITY InventoryItems.InventoryItemId was not found. Stop and inspect schema.', 1;
GO

IF COL_LENGTH(N'dbo.InventoryItems', N'RestaurantId') IS NULL
   OR COL_LENGTH(N'dbo.InventoryItems', N'ItemName') IS NULL
   OR COL_LENGTH(N'dbo.InventoryItems', N'UnitName') IS NULL
   OR COL_LENGTH(N'dbo.StockMovements', N'StockMovementId') IS NULL
   OR COL_LENGTH(N'dbo.StockMovements', N'InventoryItemId') IS NULL
   OR COL_LENGTH(N'dbo.StockMovements', N'RestaurantId') IS NULL
   OR COL_LENGTH(N'dbo.StockMovements', N'MovementDate') IS NULL
    THROW 51012, 'Inventory schema does not match the approved INT-based FreshSetup contract. Stop and inspect schema.', 1;
GO

CREATE OR ALTER PROCEDURE dbo.usp_InventoryItems_ListPaged
    @RestaurantId INT,
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @Search NVARCHAR(160) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @PageNumber=CASE WHEN @PageNumber<1 THEN 1 ELSE @PageNumber END;
    SET @PageSize=CASE WHEN @PageSize<1 THEN 25 WHEN @PageSize>101 THEN 101 ELSE @PageSize END;

    SELECT InventoryItemId AS ItemId, ItemName AS Name, UnitName AS Unit,
           CurrentStock, ReorderLevel, CostPrice, IsActive
    FROM dbo.InventoryItems
    WHERE RestaurantId=@RestaurantId AND IsDeleted=0
      AND (@Search IS NULL OR ItemName LIKE N'%'+@Search+N'%')
    ORDER BY ItemName, InventoryItemId
    OFFSET (@PageNumber-1)*@PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_StockMovements_ListPaged
    @RestaurantId INT,
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @ItemId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @PageNumber=CASE WHEN @PageNumber<1 THEN 1 ELSE @PageNumber END;
    SET @PageSize=CASE WHEN @PageSize<1 THEN 25 WHEN @PageSize>101 THEN 101 ELSE @PageSize END;

    SELECT sm.StockMovementId AS MovementId, sm.InventoryItemId AS ItemId,
           i.ItemName AS ItemName, sm.MovementType, sm.Quantity,
           sm.ReferenceNumber AS Reference, sm.Notes, sm.MovementDate AS CreatedAt
    FROM dbo.StockMovements sm
    INNER JOIN dbo.InventoryItems i ON i.InventoryItemId=sm.InventoryItemId
    WHERE sm.RestaurantId=@RestaurantId AND sm.IsDeleted=0
      AND (@ItemId IS NULL OR sm.InventoryItemId=@ItemId)
    ORDER BY sm.MovementDate DESC, sm.StockMovementId DESC
    OFFSET (@PageNumber-1)*@PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

-- Verify procedures and signatures.
SELECT p.name AS ProcedureName, prm.name AS ParameterName, TYPE_NAME(prm.user_type_id) AS DataType
FROM sys.procedures p
LEFT JOIN sys.parameters prm ON prm.object_id=p.object_id
WHERE p.name IN (N'usp_InventoryItems_ListPaged',N'usp_StockMovements_ListPaged')
ORDER BY p.name, prm.parameter_id;

-- Verify the INT key and required tenant columns.
SELECT t.name AS TableName, c.name AS ColumnName, TYPE_NAME(c.user_type_id) AS DataType, c.is_identity AS IsIdentity
FROM sys.tables t
JOIN sys.columns c ON c.object_id=t.object_id
WHERE t.name IN (N'InventoryItems',N'StockMovements')
  AND c.name IN (N'InventoryItemId',N'StockMovementId',N'RestaurantId',N'ItemName',N'UnitName',N'MovementDate');
GO
