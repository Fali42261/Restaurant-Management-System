/*
    KOT Dynamic Integration - swapDigit (INT schema)
    ------------------------------------------------
    Reuses the existing KitchenTickets table and existing API routes.
    CREATE OR ALTER is idempotent: no duplicate tables/procedures or sample rows.

    Matches FreshSetup/02_Fresh_Database_Tables.txt (INT identity keys).
*/

USE [swapDigitDb];
GO

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.KitchenTickets', N'U') IS NULL
    THROW 51501, 'dbo.KitchenTickets is missing. Run FreshSetup/02_Fresh_Database_Tables.txt first.', 1;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    THROW 51502, 'dbo.Orders is missing. Run FreshSetup/02_Fresh_Database_Tables.txt first.', 1;
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
    THROW 51503, 'dbo.OrderItems is missing. Run FreshSetup/02_Fresh_Database_Tables.txt first.', 1;
IF OBJECT_ID(N'dbo.RestaurantTables', N'U') IS NULL
    THROW 51504, 'dbo.RestaurantTables is missing. Run FreshSetup/02_Fresh_Database_Tables.txt first.', 1;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.KitchenTickets')
      AND name = N'KitchenTicketId'
      AND TYPE_NAME(system_type_id) = N'int'
)
    THROW 51505, 'Schema mismatch: KitchenTickets.KitchenTicketId must be INT.', 1;

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Orders')
      AND name = N'OrderId'
      AND TYPE_NAME(system_type_id) = N'int'
)
    THROW 51506, 'Schema mismatch: Orders.OrderId must be INT.', 1;
GO

CREATE OR ALTER PROCEDURE dbo.usp_KitchenTickets_ListPaged
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @Status NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 25 WHEN @PageSize > 101 THEN 101 ELSE @PageSize END;

    ;WITH TicketRows AS
    (
        SELECT
            kt.KitchenTicketId AS TicketId,
            kt.OrderId,
            o.OrderNumber,
            o.OrderType,
            o.RestaurantTableId AS TableId,
            COALESCE(rt.TableName, o.OrderType) AS Location,
            kt.TicketStatus AS Status,
            kt.CreatedDate AS CreatedAt,
            kt.UpdatedDate AS UpdatedAt,
            STRING_AGG(
                CONVERT(NVARCHAR(MAX), CONCAT(oi.ProductName, N' × ', CONVERT(NVARCHAR(30), oi.Quantity))),
                N', '
            ) WITHIN GROUP (ORDER BY oi.OrderItemId) AS Items
        FROM dbo.KitchenTickets AS kt
        INNER JOIN dbo.Orders AS o
            ON o.OrderId = kt.OrderId
           AND o.RestaurantId = kt.RestaurantId
        LEFT JOIN dbo.RestaurantTables AS rt
            ON rt.RestaurantTableId = o.RestaurantTableId
           AND rt.RestaurantId = o.RestaurantId
        LEFT JOIN dbo.OrderItems AS oi
            ON oi.OrderId = o.OrderId
           AND oi.RestaurantId = o.RestaurantId
           AND oi.IsDeleted = 0
        WHERE kt.IsDeleted = 0
          AND o.IsDeleted = 0
          AND kt.RestaurantId = TRY_CONVERT(INT, SESSION_CONTEXT(N'RestaurantId'))
          AND (@Status IS NULL OR kt.TicketStatus = @Status)
        GROUP BY
            kt.KitchenTicketId, kt.OrderId, o.OrderNumber, o.OrderType,
            o.RestaurantTableId, rt.TableName, kt.TicketStatus,
            kt.CreatedDate, kt.UpdatedDate
    )
    SELECT
        TicketId, OrderId, OrderNumber, OrderType, TableId, Location,
        Status, CreatedAt, UpdatedAt, COALESCE(Items, N'') AS Items
    FROM TicketRows
    ORDER BY CreatedAt DESC, TicketId DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_KitchenTicket_UpdateStatus
    @TicketId INT,
    @Status NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @RestaurantId INT = TRY_CONVERT(INT, SESSION_CONTEXT(N'RestaurantId'));
    DECLARE @CurrentStatus NVARCHAR(30);

    SELECT @CurrentStatus = TicketStatus
    FROM dbo.KitchenTickets
    WHERE KitchenTicketId = @TicketId
      AND RestaurantId = @RestaurantId
      AND IsDeleted = 0;

    IF @CurrentStatus IS NULL
    BEGIN
        SELECT CAST(0 AS INT) AS UpdatedRows, N'NotFound' AS Outcome;
        RETURN;
    END;

    IF NOT
    (
        (@CurrentStatus = N'New' AND @Status IN (N'Preparing', N'Cancelled'))
        OR (@CurrentStatus = N'Preparing' AND @Status IN (N'Ready', N'Cancelled'))
        OR (@CurrentStatus = N'Ready' AND @Status IN (N'Served', N'Cancelled'))
    )
    BEGIN
        SELECT CAST(0 AS INT) AS UpdatedRows, N'InvalidTransition' AS Outcome;
        RETURN;
    END;

    UPDATE dbo.KitchenTickets
    SET TicketStatus = @Status,
        UpdatedDate = SYSUTCDATETIME()
    WHERE KitchenTicketId = @TicketId
      AND RestaurantId = @RestaurantId
      AND IsDeleted = 0
      AND TicketStatus = @CurrentStatus;

    DECLARE @UpdatedRows INT = @@ROWCOUNT;

    SELECT
        @UpdatedRows AS UpdatedRows,
        CASE WHEN @UpdatedRows = 1 THEN N'Updated' ELSE N'Conflict' END AS Outcome;
END;
GO

SELECT
    p.name AS ProcedureName,
    OBJECT_SCHEMA_NAME(p.object_id) AS SchemaName
FROM sys.procedures AS p
WHERE p.object_id IN
(
    OBJECT_ID(N'dbo.usp_KitchenTickets_ListPaged'),
    OBJECT_ID(N'dbo.usp_KitchenTicket_UpdateStatus')
)
ORDER BY p.name;
GO

EXEC dbo.usp_KitchenTickets_ListPaged @PageNumber = 1, @PageSize = 20, @Status = NULL;
GO
