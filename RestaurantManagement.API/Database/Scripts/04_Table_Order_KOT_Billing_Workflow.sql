/*
    Table Order / KOT / Unpaid Invoice workflow
    ------------------------------------------------------------
    KOT creates an Order + KitchenTicket only.
    Billing creates one Unpaid invoice for that order.
    Cashier payment and table closure remain a separate later action.

    This script is intentionally additive and non-destructive.
    It adds a filtered unique index to prevent duplicate active invoices
    for the same order. Existing invoices and order data are not modified.
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    THROW 51001, 'Required table dbo.Orders was not found. Run the base database scripts first.', 1;
IF OBJECT_ID(N'dbo.KitchenTickets', N'U') IS NULL
    THROW 51002, 'Required table dbo.KitchenTickets was not found. Run the base database scripts first.', 1;
IF OBJECT_ID(N'dbo.Bills', N'U') IS NULL
    THROW 51003, 'Required table dbo.Bills was not found. Run the base database scripts first.', 1;
IF OBJECT_ID(N'dbo.RestaurantTables', N'U') IS NULL
    THROW 51004, 'Required table dbo.RestaurantTables was not found. Run the base database scripts first.', 1;
GO

IF EXISTS
(
    SELECT OrderId
    FROM dbo.Bills
    WHERE OrderId IS NOT NULL
      AND Status <> N'Cancelled'
    GROUP BY OrderId
    HAVING COUNT_BIG(*) > 1
)
BEGIN
    THROW 51005, 'Duplicate active invoices exist for one or more orders. Review dbo.Bills before applying the unique index.', 1;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Bills')
      AND name = N'UX_Bills_OrderId_Active'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_Bills_OrderId_Active
        ON dbo.Bills(OrderId)
        WHERE OrderId IS NOT NULL AND Status <> N'Cancelled';
END;
GO

-- Verification: one row per KOT/order and invoice status remains unpaid until cashier payment.
SELECT
    o.OrderNumber,
    o.Status AS OrderStatus,
    o.PaymentMethod AS OrderPaymentStatus,
    kt.Status AS KOTStatus,
    b.InvoiceNumber,
    b.Status AS InvoiceStatus,
    b.AmountPaid,
    b.Total
FROM dbo.Orders AS o
LEFT JOIN dbo.KitchenTickets AS kt ON kt.OrderId = o.OrderId
LEFT JOIN dbo.Bills AS b ON b.OrderId = o.OrderId AND b.Status <> N'Cancelled'
WHERE o.IsDeleted = 0
ORDER BY o.CreatedAt DESC;
GO
