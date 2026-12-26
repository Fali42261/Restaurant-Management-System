/*
  SwapDigit DEVAPI2 - Script 009
  Owner-scoped POS business tables and sync inbox ownership.
  Run after scripts 001-008.
*/
USE [SwapDigitClone];
GO

IF COL_LENGTH(N'dbo.SyncInbox', N'OwnerId') IS NULL
BEGIN
    ALTER TABLE dbo.SyncInbox ADD OwnerId UNIQUEIDENTIFIER NULL;
END;
GO

IF OBJECT_ID(N'dbo.PosOrders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PosOrders
    (
        PosOrderId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PosOrders PRIMARY KEY,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        LocalOrderId NVARCHAR(32) NOT NULL,
        OrderNumber NVARCHAR(80) NOT NULL,
        OrderType NVARCHAR(20) NOT NULL,
        TableId NVARCHAR(100) NULL,
        CustomerName NVARCHAR(200) NULL,
        Status NVARCHAR(30) NOT NULL,
        SubtotalMinor BIGINT NOT NULL,
        TaxMinor BIGINT NOT NULL,
        DiscountMinor BIGINT NOT NULL,
        TotalMinor BIGINT NOT NULL,
        Currency CHAR(3) NOT NULL,
        CreatedUtc DATETIME2(7) NOT NULL,
        ReceivedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PosOrders_Received DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_PosOrders_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.OwnerAccounts(OwnerId),
        CONSTRAINT UQ_PosOrders_Owner_Local UNIQUE (OwnerId, LocalOrderId),
        CONSTRAINT UQ_PosOrders_Owner_Number UNIQUE (OwnerId, OrderNumber),
        CONSTRAINT CK_PosOrders_Total CHECK (SubtotalMinor >= 0 AND TaxMinor >= 0 AND DiscountMinor >= 0 AND TotalMinor >= 0),
        CONSTRAINT CK_PosOrders_Type CHECK (OrderType IN (N'DineIn', N'Takeaway', N'Delivery', N'Online'))
    );
END;
GO


IF OBJECT_ID(N'dbo.PosBills', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PosBills
    (
        PosBillId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PosBills PRIMARY KEY,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        LocalBillId NVARCHAR(32) NOT NULL,
        LocalOrderId NVARCHAR(32) NOT NULL,
        BillNumber NVARCHAR(100) NOT NULL,
        SubtotalMinor BIGINT NOT NULL,
        TaxMinor BIGINT NOT NULL,
        DiscountMinor BIGINT NOT NULL,
        TotalMinor BIGINT NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        CreatedUtc DATETIME2(7) NOT NULL,
        CONSTRAINT FK_PosBills_Order FOREIGN KEY (OwnerId, LocalOrderId) REFERENCES dbo.PosOrders(OwnerId, LocalOrderId),
        CONSTRAINT UQ_PosBills_Owner_Local UNIQUE (OwnerId, LocalBillId),
        CONSTRAINT UQ_PosBills_Owner_Number UNIQUE (OwnerId, BillNumber),
        CONSTRAINT CK_PosBills_Total CHECK (SubtotalMinor >= 0 AND TaxMinor >= 0 AND DiscountMinor >= 0 AND TotalMinor >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.PosOrderItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PosOrderItems
    (
        PosOrderItemId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PosOrderItems PRIMARY KEY,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        LocalItemId NVARCHAR(32) NOT NULL,
        LocalOrderId NVARCHAR(32) NOT NULL,
        MenuItemId NVARCHAR(100) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        FoodType NVARCHAR(20) NOT NULL,
        Quantity INT NOT NULL,
        UnitPriceMinor BIGINT NOT NULL,
        LineTotalMinor BIGINT NOT NULL,
        Variant NVARCHAR(150) NULL,
        AddOnsJson NVARCHAR(MAX) NULL,
        Notes NVARCHAR(500) NULL,
        CONSTRAINT FK_PosOrderItems_Order FOREIGN KEY (OwnerId, LocalOrderId) REFERENCES dbo.PosOrders(OwnerId, LocalOrderId),
        CONSTRAINT UQ_PosOrderItems_Owner_Local UNIQUE (OwnerId, LocalItemId),
        CONSTRAINT CK_PosOrderItems_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_PosOrderItems_FoodType CHECK (FoodType IN (N'Veg', N'Non-Veg')),
        CONSTRAINT CK_PosOrderItems_AddOns CHECK (AddOnsJson IS NULL OR ISJSON(AddOnsJson) = 1)
    );
END;
GO

IF OBJECT_ID(N'dbo.PosPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PosPayments
    (
        PosPaymentId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PosPayments PRIMARY KEY,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        LocalPaymentId NVARCHAR(32) NOT NULL,
        LocalOrderId NVARCHAR(32) NOT NULL,
        Method NVARCHAR(30) NOT NULL,
        AmountMinor BIGINT NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        IdempotencyKey NVARCHAR(64) NOT NULL,
        CreatedUtc DATETIME2(7) NOT NULL,
        CONSTRAINT FK_PosPayments_Order FOREIGN KEY (OwnerId, LocalOrderId) REFERENCES dbo.PosOrders(OwnerId, LocalOrderId),
        CONSTRAINT UQ_PosPayments_Owner_Local UNIQUE (OwnerId, LocalPaymentId),
        CONSTRAINT UQ_PosPayments_Idempotency UNIQUE (OwnerId, IdempotencyKey),
        CONSTRAINT CK_PosPayments_Amount CHECK (AmountMinor >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.PosKotTickets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PosKotTickets
    (
        PosKotTicketId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PosKotTickets PRIMARY KEY,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        LocalKotId NVARCHAR(32) NOT NULL,
        LocalOrderId NVARCHAR(32) NOT NULL,
        TicketNumber NVARCHAR(100) NOT NULL,
        KitchenStation NVARCHAR(100) NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        CreatedUtc DATETIME2(7) NOT NULL,
        CONSTRAINT FK_PosKotTickets_Order FOREIGN KEY (OwnerId, LocalOrderId) REFERENCES dbo.PosOrders(OwnerId, LocalOrderId),
        CONSTRAINT UQ_PosKotTickets_Owner_Local UNIQUE (OwnerId, LocalKotId),
        CONSTRAINT UQ_PosKotTickets_Owner_Ticket UNIQUE (OwnerId, TicketNumber)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PosOrders_Owner_Created' AND object_id = OBJECT_ID(N'dbo.PosOrders'))
    CREATE INDEX IX_PosOrders_Owner_Created ON dbo.PosOrders(OwnerId, CreatedUtc DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SyncInbox_Owner_Cursor' AND object_id = OBJECT_ID(N'dbo.SyncInbox'))
    CREATE INDEX IX_SyncInbox_Owner_Cursor ON dbo.SyncInbox(OwnerId, SyncInboxId);
GO
