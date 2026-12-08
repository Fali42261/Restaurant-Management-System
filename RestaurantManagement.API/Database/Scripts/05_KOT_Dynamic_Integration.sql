/*
    KOT Dynamic Integration - swapDigit
    ------------------------------------
    Reuses the existing dbo.KitchenTickets table and existing API routes:
      GET  /api/v1/kots
      PUT  /api/v1/kots/{id}/status

    This is an idempotent CREATE OR ALTER script. It does not create tables,
    duplicate procedures, seed sample tickets, or modify existing ticket data.

    IMPORTANT:
    The current API contract uses UNIQUEIDENTIFIER keys. This script validates
    that schema before changing the existing KOT procedures. Do not run it on
    the alternate FreshSetup schema that defines OrderId/TicketId as INT.
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.KitchenTickets', N'U') IS NULL
    THROW 51501, 'dbo.KitchenTickets is missing. Apply the matching restaurant database schema first.', 1;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    THROW 51502, 'dbo.Orders is missing. Apply the matching restaurant database schema first.', 1;
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
    THROW 51503, 'dbo.OrderItems is missing. Apply the matching restaurant database schema first.', 1;
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
    THROW 51504, 'dbo.Products is missing. Apply the matching restaurant database schema first.', 1;
IF OBJECT_ID(N'dbo.RestaurantTables', N'U') IS NULL
    THROW 51505, 'dbo.RestaurantTables is missing. Apply the matching restaurant database schema first.', 1;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.KitchenTickets')
      AND name = N'TicketId'
      AND TYPE_NAME(system_type_id) = N'uniqueidentifier'
)
    THROW 51506, 'Schema mismatch: dbo.KitchenTickets.TicketId must be UNIQUEIDENTIFIER for the current API.', 1;

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Orders')
      AND name = N'OrderId'
      AND TYPE_NAME(system_type_id) = N'uniqueidentifier'
)
    THROW 51507, 'Schema mismatch: dbo.Orders.OrderId must be UNIQUEIDENTIFIER for the current API.', 1;
GO

CREATE OR ALTER PROCEDURE dbo.usp_KitchenTickets_ListPaged
    @PageNumber INT = 1,
    @PageSize INT = 26,
    @Status NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE
        WHEN @PageSize < 1 THEN 26
        WHEN @PageSize > 101 THEN 101
        ELSE @PageSize
    END;

    ;WITH TicketRows AS
    (
        SELECT
            k.TicketId,
            k.OrderId,
            o.OrderNumber,
            o.OrderType,
            o.TableId,
            COALESCE(t.Name, o.OrderType) AS Location,
            k.Status,
            k.CreatedAt,
            k.UpdatedAt,
            STRING_AGG(
                CONVERT(NVARCHAR(MAX), CONCAT(p.Name, N' × ', oi.Quantity)),
                N', '
            ) WITHIN GROUP (ORDER BY p.Name) AS Items
        FROM dbo.KitchenTickets AS k
        INNER JOIN dbo.Orders AS o ON o.OrderId = k.OrderId
        LEFT JOIN dbo.RestaurantTables AS t ON t.TableId = o.TableId
        LEFT JOIN dbo.OrderItems AS oi ON oi.OrderId = o.OrderId
        LEFT JOIN dbo.Products AS p ON p.ProductId = oi.ProductId
        WHERE o.IsDeleted = 0
          AND (@Status IS NULL OR k.Status = @Status)
        GROUP BY
            k.TicketId, k.OrderId, o.OrderNumber, o.OrderType, o.TableId,
            t.Name, k.Status, k.CreatedAt, k.UpdatedAt
    )
    SELECT
        TicketId, OrderId, OrderNumber, OrderType, TableId, Location,
        Status, CreatedAt, UpdatedAt, COALESCE(Items, N'') AS Items
    FROM TicketRows
    ORDER BY CreatedAt DESC, TicketId
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_KitchenTicket_UpdateStatus
    @TicketId UNIQUEIDENTIFIER,
    @Status NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CurrentStatus NVARCHAR(30);

    SELECT @CurrentStatus = Status
    FROM dbo.KitchenTickets
    WHERE TicketId = @TicketId;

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
    SET Status = @Status,
        UpdatedAt = SYSUTCDATETIME()
    WHERE TicketId = @TicketId
      AND Status = @CurrentStatus;

    DECLARE @UpdatedRows INT = @@ROWCOUNT;

    SELECT
        @UpdatedRows AS UpdatedRows,
        CASE WHEN @UpdatedRows = 1 THEN N'Updated' ELSE N'Conflict' END AS Outcome;
END;
GO

-- Verification: confirm the existing procedures are present and list recent tickets.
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

EXEC dbo.usp_KitchenTickets_ListPaged
    @PageNumber = 1,
    @PageSize = 20,
    @Status = NULL;
GO
