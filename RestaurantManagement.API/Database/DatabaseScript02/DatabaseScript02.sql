/*
================================================================================
SWAPDIGIT - DATABASE SCRIPT 02 (SINGLE CONSOLIDATED INSTALL / ALIGNMENT)
Target: swapDigitDb | SQL Server | INT IDENTITY schema

Run this ONE file in SSMS. It includes the additive schema installer,
current API stored-procedure contracts, reference seeds, indexes, notification
triggers, and post-install object verification.

SAFETY:
- Does not DROP DATABASE, DROP TABLE, or TRUNCATE TABLE.
- Does not recreate existing tables or delete business data.
- Creates swapDigitDb only when it does not already exist.
- Stops on incompatible legacy/GUID schema or duplicate-data blockers.
- Back up the database before execution. Review every result set and error.
================================================================================
*/

/*
================================================================================
SWAPDIGIT - COMPLETE INT DATABASE INSTALL / ALIGNMENT
Database: swapDigitDb
Branch: DevApi
Purpose:
  - Create missing base tables without dropping or recreating existing tables.
  - Preserve all existing data.
  - Reuse existing INT identity schema and existing object names.
  - Apply the current API stored-procedure contracts for Auth, Dashboard,
    Reservations, Reports, Staff, KOT and Store/Godown.
  - Seed only missing global reference rows.
  - Fail fast if an existing table is structurally incompatible.

IMPORTANT:
  - This script contains NO DROP DATABASE, DROP TABLE, TRUNCATE or data wipe.
  - Existing tables are never recreated.
  - It does not convert a GUID schema to INT. If a GUID/old schema is detected,
    execution stops and requires a separately reviewed data migration.
  - Take a SQL backup before running any schema migration.
  - Run this single script in SSMS against the intended SQL Server instance.
================================================================================
*/
/*
===============================================================================
SWAPDIGIT - COMPLETE INT DATABASE INSTALL / ALIGNMENT
Database: swapDigitDb
Execution: Run this single consolidated script in SSMS.
This is the approved additive alignment script for the current INT schema.
It does NOT drop the database, drop tables, truncate data, or recreate tables.
Existing tables are validated; incompatible legacy/GUID schemas stop for review.
===============================================================================
*/

USE master;
GO
IF DB_ID(N'swapDigitDb') IS NULL
    CREATE DATABASE [swapDigitDb];
GO
USE [swapDigitDb];
GO


SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

/* ============================================================================
   01. IDENTITY, ACCESS & TENANT FOUNDATION
============================================================================ */

IF OBJECT_ID(N'dbo.Users',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
(
    UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL,
    Email NVARCHAR(256) NOT NULL,
    MobileNumber NVARCHAR(25) NULL,
    PasswordHash NVARCHAR(500) NOT NULL,
    IsEmailVerified BIT NOT NULL CONSTRAINT DF_Users_IsEmailVerified DEFAULT(0),
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT(1),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Users_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL
);
END;
GO

IF OBJECT_ID(N'dbo.Roles',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles
(
    RoleId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    RoleName NVARCHAR(60) NOT NULL,
    RestaurantId INT NULL,
    Description NVARCHAR(250) NULL,
    IsSystemRole BIT NOT NULL CONSTRAINT DF_Roles_IsSystemRole DEFAULT(0),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Roles_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Roles_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL
);
END;
GO

IF OBJECT_ID(N'dbo.Permissions',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Permissions
(
    PermissionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY,
    PermissionCode NVARCHAR(100) NOT NULL,
    PermissionName NVARCHAR(150) NOT NULL,
    ModuleName NVARCHAR(80) NOT NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Permissions_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Permissions_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT UQ_Permissions_PermissionCode UNIQUE(PermissionCode)
);
END;
GO

IF OBJECT_ID(N'dbo.RolePermissions',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RolePermissions
(
    RolePermissionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RolePermissions PRIMARY KEY,
    RoleId INT NOT NULL,
    PermissionId INT NOT NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_RolePermissions_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RolePermissions_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY(RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY(PermissionId) REFERENCES dbo.Permissions(PermissionId),
    CONSTRAINT UQ_RolePermissions_Role_Permission UNIQUE(RoleId, PermissionId)
);
END;
GO

IF OBJECT_ID(N'dbo.Restaurants',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Restaurants
(
    RestaurantId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Restaurants PRIMARY KEY,
    RestaurantName NVARCHAR(180) NOT NULL,
    RestaurantCode NVARCHAR(40) NULL,
    Email NVARCHAR(256) NULL,
    PhoneNumber NVARCHAR(25) NULL,
    AddressLine1 NVARCHAR(250) NULL,
    AddressLine2 NVARCHAR(250) NULL,
    City NVARCHAR(100) NULL,
    State NVARCHAR(100) NULL,
    PostalCode NVARCHAR(20) NULL,
    Country NVARCHAR(100) NULL,
    TimeZoneId NVARCHAR(100) NULL,
    LogoUrl NVARCHAR(1000) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Restaurants_IsActive DEFAULT(1),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Restaurants_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Restaurants_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT CK_Restaurants_RestaurantName CHECK(LEN(LTRIM(RTRIM(RestaurantName)))>0)
);
END;
GO

/* Duplicate blockers are checked before any active-name unique index is created. */
IF EXISTS(SELECT 1 FROM dbo.Users WHERE IsDeleted=0 GROUP BY Email HAVING COUNT_BIG(*)>1)
    THROW 51020,'Duplicate active email addresses exist in dbo.Users. Resolve duplicates before unique indexes.',1;
IF EXISTS(SELECT 1 FROM dbo.Users WHERE IsDeleted=0 AND MobileNumber IS NOT NULL GROUP BY MobileNumber HAVING COUNT_BIG(*)>1)
    THROW 51021,'Duplicate active mobile numbers exist in dbo.Users. Resolve duplicates before unique indexes.',1;
IF EXISTS(SELECT 1 FROM dbo.Restaurants WHERE IsDeleted=0 GROUP BY LOWER(LTRIM(RTRIM(RestaurantName))) HAVING COUNT_BIG(*)>1)
    THROW 51022,'Duplicate active restaurant names exist. Resolve duplicates before unique index.',1;
IF EXISTS(SELECT 1 FROM dbo.Restaurants WHERE IsDeleted=0 AND RestaurantCode IS NOT NULL GROUP BY RestaurantCode HAVING COUNT_BIG(*)>1)
    THROW 51023,'Duplicate active restaurant codes exist. Resolve duplicates before unique index.',1;
GO

/* One user can belong to many restaurants and have a different role per restaurant. */
/* Enforce unique restaurant names (case-insensitive and whitespace-trimmed). */
IF COL_LENGTH(N'dbo.Restaurants',N'RestaurantNameNormalized') IS NULL
BEGIN
    ALTER TABLE dbo.Restaurants
    ADD RestaurantNameNormalized AS LOWER(LTRIM(RTRIM(RestaurantName))) PERSISTED;
END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Restaurants') AND name=N'UX_Restaurants_Name_Active')
    CREATE UNIQUE INDEX UX_Restaurants_Name_Active ON dbo.Restaurants(RestaurantNameNormalized) WHERE IsDeleted=0;
GO

IF OBJECT_ID(N'dbo.UserRestaurants',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserRestaurants
(
    UserRestaurantId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserRestaurants PRIMARY KEY,
    UserId INT NOT NULL,
    RestaurantId INT NOT NULL,
    RoleId INT NOT NULL,
    IsDefaultRestaurant BIT NOT NULL CONSTRAINT DF_UserRestaurants_IsDefault DEFAULT(0),
    JoinedDate DATETIME2(0) NOT NULL CONSTRAINT DF_UserRestaurants_JoinedDate DEFAULT(SYSUTCDATETIME()),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_UserRestaurants_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_UserRestaurants_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_UserRestaurants_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_UserRestaurants_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_UserRestaurants_Roles FOREIGN KEY(RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT UQ_UserRestaurants_User_Restaurant UNIQUE(UserId, RestaurantId)
);
END;
GO

/* ============================================================================
   02. SUBSCRIPTIONS & RESTAURANT SETTINGS
============================================================================ */

IF OBJECT_ID(N'dbo.SubscriptionPlans',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionPlans
(
    SubscriptionPlanId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionPlans PRIMARY KEY,
    PlanCode NVARCHAR(40) NOT NULL,
    PlanName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    MonthlyPrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_SubscriptionPlans_MonthlyPrice DEFAULT(0),
    QuarterlyPrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_SubscriptionPlans_QuarterlyPrice DEFAULT(0),
    YearlyPrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_SubscriptionPlans_YearlyPrice DEFAULT(0),
    TrialDays INT NOT NULL CONSTRAINT DF_SubscriptionPlans_TrialDays DEFAULT(0),
    FeaturesJson NVARCHAR(MAX) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_SubscriptionPlans_IsActive DEFAULT(1),
    SortOrder INT NOT NULL CONSTRAINT DF_SubscriptionPlans_SortOrder DEFAULT(0),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_SubscriptionPlans_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_SubscriptionPlans_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT UQ_SubscriptionPlans_PlanCode UNIQUE(PlanCode),
    CONSTRAINT CK_SubscriptionPlans_Prices CHECK(MonthlyPrice>=0 AND QuarterlyPrice>=0 AND YearlyPrice>=0 AND TrialDays>=0)
);
END;
GO

IF OBJECT_ID(N'dbo.Subscriptions',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Subscriptions
(
    SubscriptionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Subscriptions PRIMARY KEY,
    RestaurantId INT NOT NULL,
    SubscriptionPlanId INT NOT NULL,
    StartsDate DATETIME2(0) NOT NULL,
    EndDate DATETIME2(0) NOT NULL,
    Status NVARCHAR(30) NOT NULL,
    BillingCycle NVARCHAR(20) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Subscriptions_Amount DEFAULT(0),
    AutoRenew BIT NOT NULL CONSTRAINT DF_Subscriptions_AutoRenew DEFAULT(0),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Subscriptions_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Subscriptions_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Subscriptions_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_Subscriptions_SubscriptionPlans FOREIGN KEY(SubscriptionPlanId) REFERENCES dbo.SubscriptionPlans(SubscriptionPlanId),
    CONSTRAINT CK_Subscriptions_Dates CHECK(EndDate>=StartsDate),
    CONSTRAINT CK_Subscriptions_Amount CHECK(Amount>=0)
);
END;
GO

IF OBJECT_ID(N'dbo.SubscriptionAudit',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionAudit
(
    SubscriptionAuditId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionAudit PRIMARY KEY,
    SubscriptionId INT NOT NULL,
    RestaurantId INT NOT NULL,
    ActionType NVARCHAR(40) NOT NULL,
    OldValuesJson NVARCHAR(MAX) NULL,
    NewValuesJson NVARCHAR(MAX) NULL,
    ActionDate DATETIME2(0) NOT NULL CONSTRAINT DF_SubscriptionAudit_ActionDate DEFAULT(SYSUTCDATETIME()),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_SubscriptionAudit_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_SubscriptionAudit_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_SubscriptionAudit_Subscriptions FOREIGN KEY(SubscriptionId) REFERENCES dbo.Subscriptions(SubscriptionId),
    CONSTRAINT FK_SubscriptionAudit_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId)
);
END;
GO

IF OBJECT_ID(N'dbo.RestaurantSettings',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RestaurantSettings
(
    RestaurantSettingId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RestaurantSettings PRIMARY KEY,
    RestaurantId INT NOT NULL,
    SettingKey NVARCHAR(120) NOT NULL,
    SettingValue NVARCHAR(MAX) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_RestaurantSettings_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RestaurantSettings_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_RestaurantSettings_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT UQ_RestaurantSettings_Restaurant_Key UNIQUE(RestaurantId, SettingKey)
);
END;
GO

/* ============================================================================
   03. MENU, CATEGORIES & PRODUCTS
============================================================================ */

IF OBJECT_ID(N'dbo.Categories',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
(
    CategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    RestaurantId INT NOT NULL,
    CategoryName NVARCHAR(120) NOT NULL,
    Description NVARCHAR(500) NULL,
    SortOrder INT NOT NULL CONSTRAINT DF_Categories_SortOrder DEFAULT(0),
    IsActive BIT NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT(1),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Categories_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Categories_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Categories_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT UQ_Categories_Restaurant_Name UNIQUE(RestaurantId, CategoryName)
);
END;
GO

IF OBJECT_ID(N'dbo.Products',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
(
    ProductId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    RestaurantId INT NOT NULL,
    CategoryId INT NULL,
    ProductName NVARCHAR(160) NOT NULL,
    Description NVARCHAR(1000) NULL,
    SKU NVARCHAR(60) NULL,
    Price DECIMAL(18,2) NOT NULL,
    ImageUrl NVARCHAR(1000) NULL,
    IsAvailable BIT NOT NULL CONSTRAINT DF_Products_IsAvailable DEFAULT(1),
    IsVeg BIT NOT NULL CONSTRAINT DF_Products_IsVeg DEFAULT(1),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Products_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Products_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Products_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_Products_Categories FOREIGN KEY(CategoryId) REFERENCES dbo.Categories(CategoryId),
    CONSTRAINT CK_Products_Price CHECK(Price>=0)
);
END;
GO

/* Additive menu-unit migration; preserves existing product records. */
IF COL_LENGTH(N'dbo.Products',N'Unit') IS NULL
BEGIN
    ALTER TABLE dbo.Products ADD Unit NVARCHAR(40) NOT NULL
        CONSTRAINT DF_Products_Unit DEFAULT(N'1 Piece') WITH VALUES;
END;
GO

/* ============================================================================
   04. FLOOR & TABLE MANAGEMENT
============================================================================ */

IF OBJECT_ID(N'dbo.Floors',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Floors
(
    FloorId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Floors PRIMARY KEY,
    RestaurantId INT NOT NULL,
    FloorName NVARCHAR(100) NOT NULL,
    SortOrder INT NOT NULL CONSTRAINT DF_Floors_SortOrder DEFAULT(0),
    IsActive BIT NOT NULL CONSTRAINT DF_Floors_IsActive DEFAULT(1),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Floors_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Floors_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Floors_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId)
);
END;
GO

IF OBJECT_ID(N'dbo.RestaurantTables',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RestaurantTables
(
    RestaurantTableId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RestaurantTables PRIMARY KEY,
    RestaurantId INT NOT NULL,
    FloorId INT NOT NULL,
    TableName NVARCHAR(50) NOT NULL,
    Capacity INT NOT NULL,
    TableStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_RestaurantTables_Status DEFAULT('Available'),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_RestaurantTables_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RestaurantTables_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_RestaurantTables_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_RestaurantTables_Floors FOREIGN KEY(FloorId) REFERENCES dbo.Floors(FloorId),
    CONSTRAINT CK_RestaurantTables_Capacity CHECK(Capacity>0)
);
END;
GO

/* ============================================================================
   05. ORDERS, POS, BILLING & PAYMENTS
============================================================================ */

IF OBJECT_ID(N'dbo.Orders',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders
(
    OrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    RestaurantId INT NOT NULL,
    OrderNumber NVARCHAR(40) NOT NULL,
    OrderType NVARCHAR(30) NOT NULL,
    RestaurantTableId INT NULL,
    CustomerName NVARCHAR(150) NULL,
    CustomerMobile NVARCHAR(25) NULL,
    Subtotal DECIMAL(18,2) NOT NULL,
    DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_Discount DEFAULT(0),
    TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_Tax DEFAULT(0),
    ServiceCharge DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ServiceCharge DEFAULT(0),
    TotalAmount DECIMAL(18,2) NOT NULL,
    OrderStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Orders_Status DEFAULT('Placed'),
    PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Orders_PaymentStatus DEFAULT('Pending'),
    Notes NVARCHAR(1000) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Orders_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Orders_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Orders_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_Orders_RestaurantTables FOREIGN KEY(RestaurantTableId) REFERENCES dbo.RestaurantTables(RestaurantTableId),
    CONSTRAINT UQ_Orders_Restaurant_OrderNumber UNIQUE(RestaurantId, OrderNumber),
    CONSTRAINT CK_Orders_Amounts CHECK(Subtotal>=0 AND DiscountAmount>=0 AND TaxAmount>=0 AND ServiceCharge>=0 AND TotalAmount>=0)
);
END;
GO

IF OBJECT_ID(N'dbo.OrderItems',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderItems
(
    OrderItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    RestaurantId INT NOT NULL,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName NVARCHAR(160) NOT NULL,
    Quantity DECIMAL(18,3) NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OrderItems_Discount DEFAULT(0),
    LineTotal DECIMAL(18,2) NOT NULL,
    Notes NVARCHAR(500) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_OrderItems_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_OrderItems_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_OrderItems_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY(OrderId) REFERENCES dbo.Orders(OrderId),
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(ProductId),
    CONSTRAINT CK_OrderItems_Quantity CHECK(Quantity>0),
    CONSTRAINT CK_OrderItems_Amounts CHECK(UnitPrice>=0 AND DiscountAmount>=0 AND LineTotal>=0)
);
END;
GO

IF OBJECT_ID(N'dbo.Bills',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bills
(
    BillId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bills PRIMARY KEY,
    RestaurantId INT NOT NULL,
    OrderId INT NULL,
    InvoiceNumber NVARCHAR(50) NOT NULL,
    Subtotal DECIMAL(18,2) NOT NULL,
    DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bills_Discount DEFAULT(0),
    TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bills_Tax DEFAULT(0),
    TotalAmount DECIMAL(18,2) NOT NULL,
    AmountPaid DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bills_AmountPaid DEFAULT(0),
    BalanceAmount AS (TotalAmount-AmountPaid) PERSISTED,
    BillStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bills_Status DEFAULT('Unpaid'),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Bills_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Bills_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Bills_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_Bills_Orders FOREIGN KEY(OrderId) REFERENCES dbo.Orders(OrderId),
    CONSTRAINT UQ_Bills_Restaurant_Invoice UNIQUE(RestaurantId, InvoiceNumber),
    CONSTRAINT CK_Bills_Amounts CHECK(Subtotal>=0 AND DiscountAmount>=0 AND TaxAmount>=0 AND TotalAmount>=0 AND AmountPaid>=0)
);
END;
GO

IF OBJECT_ID(N'dbo.Payments',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Payments
(
    PaymentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
    RestaurantId INT NOT NULL,
    OrderId INT NULL,
    BillId INT NULL,
    PaymentReference NVARCHAR(80) NULL,
    PaymentMethod NVARCHAR(30) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Payments_Status DEFAULT('Completed'),
    CashReceived DECIMAL(18,2) NOT NULL CONSTRAINT DF_Payments_CashReceived DEFAULT(0),
    ChangeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Payments_ChangeAmount DEFAULT(0),
    PaidDate DATETIME2(0) NOT NULL CONSTRAINT DF_Payments_PaidDate DEFAULT(SYSUTCDATETIME()),
    Notes NVARCHAR(500) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Payments_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Payments_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Payments_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_Payments_Orders FOREIGN KEY(OrderId) REFERENCES dbo.Orders(OrderId),
    CONSTRAINT FK_Payments_Bills FOREIGN KEY(BillId) REFERENCES dbo.Bills(BillId),
    CONSTRAINT CK_Payments_Amount CHECK(Amount>0)
);
END;
GO

IF COL_LENGTH(N'dbo.Payments',N'CashReceived') IS NULL
    ALTER TABLE dbo.Payments ADD CashReceived DECIMAL(18,2) NOT NULL CONSTRAINT DF_Payments_CashReceived DEFAULT(0) WITH VALUES;
IF COL_LENGTH(N'dbo.Payments',N'ChangeAmount') IS NULL
    ALTER TABLE dbo.Payments ADD ChangeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Payments_ChangeAmount DEFAULT(0) WITH VALUES;
GO

/* ============================================================================
   06. KITCHEN & RESERVATIONS
============================================================================ */

IF OBJECT_ID(N'dbo.KitchenTickets',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KitchenTickets
(
    KitchenTicketId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_KitchenTickets PRIMARY KEY,
    RestaurantId INT NOT NULL,
    OrderId INT NOT NULL,
    TicketNumber NVARCHAR(40) NULL,
    TicketStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_KitchenTickets_Status DEFAULT('New'),
    StartedDate DATETIME2(0) NULL,
    CompletedDate DATETIME2(0) NULL,
    Notes NVARCHAR(500) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_KitchenTickets_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_KitchenTickets_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_KitchenTickets_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_KitchenTickets_Orders FOREIGN KEY(OrderId) REFERENCES dbo.Orders(OrderId)
);
END;
GO

IF OBJECT_ID(N'dbo.Reservations',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Reservations
(
    ReservationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reservations PRIMARY KEY,
    RestaurantId INT NOT NULL,
    RestaurantTableId INT NULL,
    GuestName NVARCHAR(150) NOT NULL,
    MobileNumber NVARCHAR(25) NOT NULL,
    GuestEmail NVARCHAR(256) NULL,
    ReservationDate DATE NOT NULL,
    ReservationTime TIME(0) NOT NULL,
    GuestCount INT NOT NULL,
    ReservationStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Reservations_Status DEFAULT('Pending'),
    SpecialRequest NVARCHAR(1000) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Reservations_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Reservations_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Reservations_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_Reservations_RestaurantTables FOREIGN KEY(RestaurantTableId) REFERENCES dbo.RestaurantTables(RestaurantTableId),
    CONSTRAINT CK_Reservations_GuestCount CHECK(GuestCount>0)
);
END;
GO

/* ============================================================================
   07. STORE, GODOWN, INVENTORY, SUPPLIERS & PURCHASE
============================================================================ */

IF OBJECT_ID(N'dbo.InventoryCategories',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InventoryCategories
(
    InventoryCategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryCategories PRIMARY KEY,
    RestaurantId INT NOT NULL,
    CategoryName NVARCHAR(120) NOT NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_InventoryCategories_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_InventoryCategories_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_InventoryCategories_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT UQ_InventoryCategories_Restaurant_Name UNIQUE(RestaurantId, CategoryName)
);
END;
GO

IF OBJECT_ID(N'dbo.InventoryItems',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InventoryItems
(
    InventoryItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryItems PRIMARY KEY,
    RestaurantId INT NOT NULL,
    InventoryCategoryId INT NULL,
    ItemName NVARCHAR(160) NOT NULL,
    SKU NVARCHAR(60) NULL,
    UnitName NVARCHAR(30) NOT NULL,
    CurrentStock DECIMAL(18,3) NOT NULL CONSTRAINT DF_InventoryItems_CurrentStock DEFAULT(0),
    ReorderLevel DECIMAL(18,3) NOT NULL CONSTRAINT DF_InventoryItems_ReorderLevel DEFAULT(0),
    CostPrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_InventoryItems_CostPrice DEFAULT(0),
    IsActive BIT NOT NULL CONSTRAINT DF_InventoryItems_IsActive DEFAULT(1),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_InventoryItems_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_InventoryItems_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_InventoryItems_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_InventoryItems_InventoryCategories FOREIGN KEY(InventoryCategoryId) REFERENCES dbo.InventoryCategories(InventoryCategoryId),
    CONSTRAINT CK_InventoryItems_Stock CHECK(CurrentStock>=0 AND ReorderLevel>=0 AND CostPrice>=0)
);
END;
GO

IF OBJECT_ID(N'dbo.StockMovements',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockMovements
(
    StockMovementId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StockMovements PRIMARY KEY,
    RestaurantId INT NOT NULL,
    InventoryItemId INT NOT NULL,
    MovementType NVARCHAR(10) NOT NULL,
    Quantity DECIMAL(18,3) NOT NULL,
    UnitCost DECIMAL(18,2) NULL,
    ReferenceNumber NVARCHAR(100) NULL,
    Notes NVARCHAR(500) NULL,
    MovementDate DATETIME2(0) NOT NULL CONSTRAINT DF_StockMovements_MovementDate DEFAULT(SYSUTCDATETIME()),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_StockMovements_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_StockMovements_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_StockMovements_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_StockMovements_InventoryItems FOREIGN KEY(InventoryItemId) REFERENCES dbo.InventoryItems(InventoryItemId),
    CONSTRAINT CK_StockMovements_Type CHECK(MovementType IN('IN','OUT','ADJUSTMENT')),
    CONSTRAINT CK_StockMovements_Quantity CHECK(Quantity>0)
);
END;
GO

IF OBJECT_ID(N'dbo.Suppliers',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Suppliers
(
    SupplierId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Suppliers PRIMARY KEY,
    RestaurantId INT NOT NULL,
    SupplierName NVARCHAR(180) NOT NULL,
    ContactPerson NVARCHAR(150) NULL,
    MobileNumber NVARCHAR(25) NULL,
    Email NVARCHAR(256) NULL,
    Address NVARCHAR(500) NULL,
    TaxRegistrationNumber NVARCHAR(50) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Suppliers_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Suppliers_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_Suppliers_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId)
);
END;
GO

IF OBJECT_ID(N'dbo.PurchaseOrders',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PurchaseOrders
(
    PurchaseOrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PurchaseOrders PRIMARY KEY,
    RestaurantId INT NOT NULL,
    SupplierId INT NOT NULL,
    PurchaseOrderNumber NVARCHAR(50) NOT NULL,
    PurchaseDate DATE NOT NULL,
    Subtotal DECIMAL(18,2) NOT NULL,
    TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_PurchaseOrders_Tax DEFAULT(0),
    TotalAmount DECIMAL(18,2) NOT NULL,
    PurchaseStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_PurchaseOrders_Status DEFAULT('Draft'),
    Notes NVARCHAR(1000) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_PurchaseOrders_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_PurchaseOrders_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_PurchaseOrders_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_PurchaseOrders_Suppliers FOREIGN KEY(SupplierId) REFERENCES dbo.Suppliers(SupplierId),
    CONSTRAINT UQ_PurchaseOrders_Restaurant_Number UNIQUE(RestaurantId, PurchaseOrderNumber),
    CONSTRAINT CK_PurchaseOrders_Amounts CHECK(Subtotal>=0 AND TaxAmount>=0 AND TotalAmount>=0)
);
END;
GO

IF OBJECT_ID(N'dbo.PurchaseOrderItems',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PurchaseOrderItems
(
    PurchaseOrderItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PurchaseOrderItems PRIMARY KEY,
    RestaurantId INT NOT NULL,
    PurchaseOrderId INT NOT NULL,
    InventoryItemId INT NOT NULL,
    Quantity DECIMAL(18,3) NOT NULL,
    UnitCost DECIMAL(18,2) NOT NULL,
    LineTotal DECIMAL(18,2) NOT NULL,
    ReceivedQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_PurchaseOrderItems_Received DEFAULT(0),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_PurchaseOrderItems_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_PurchaseOrderItems_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_PurchaseOrderItems_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_PurchaseOrderItems_PurchaseOrders FOREIGN KEY(PurchaseOrderId) REFERENCES dbo.PurchaseOrders(PurchaseOrderId),
    CONSTRAINT FK_PurchaseOrderItems_InventoryItems FOREIGN KEY(InventoryItemId) REFERENCES dbo.InventoryItems(InventoryItemId),
    CONSTRAINT CK_PurchaseOrderItems_Quantities CHECK(Quantity>0 AND ReceivedQuantity>=0 AND ReceivedQuantity<=Quantity),
    CONSTRAINT CK_PurchaseOrderItems_Cost CHECK(UnitCost>=0 AND LineTotal>=0)
);
END;
GO

/* ============================================================================
   08. SUPPORT & AUDIT
============================================================================ */

IF OBJECT_ID(N'dbo.SupportTickets',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportTickets
(
    SupportTicketId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupportTickets PRIMARY KEY,
    RestaurantId INT NULL,
    Subject NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    Priority NVARCHAR(20) NOT NULL CONSTRAINT DF_SupportTickets_Priority DEFAULT('Normal'),
    TicketStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_SupportTickets_Status DEFAULT('Open'),
    AssignedToUserId INT NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_SupportTickets_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_SupportTickets_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_SupportTickets_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_SupportTickets_AssignedTo FOREIGN KEY(AssignedToUserId) REFERENCES dbo.Users(UserId)
);
END;
GO

IF OBJECT_ID(N'dbo.SupportTicketMessages',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportTicketMessages
(
    SupportTicketMessageId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupportTicketMessages PRIMARY KEY,
    SupportTicketId INT NOT NULL,
    MessageText NVARCHAR(MAX) NOT NULL,
    IsInternal BIT NOT NULL CONSTRAINT DF_SupportTicketMessages_IsInternal DEFAULT(0),
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_SupportTicketMessages_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_SupportTicketMessages_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_SupportTicketMessages_SupportTickets FOREIGN KEY(SupportTicketId) REFERENCES dbo.SupportTickets(SupportTicketId)
);
END;
GO

IF OBJECT_ID(N'dbo.AuditLogs',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
(
    AuditLogId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,
    RestaurantId INT NULL,
    UserId INT NULL,
    EntityName NVARCHAR(128) NOT NULL,
    EntityId INT NULL,
    ActionName NVARCHAR(40) NOT NULL,
    OldValuesJson NVARCHAR(MAX) NULL,
    NewValuesJson NVARCHAR(MAX) NULL,
    IpAddress NVARCHAR(64) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_AuditLogs_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_AuditLogs_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_AuditLogs_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId),
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId)
);
END;
GO

IF OBJECT_ID(N'dbo.RefreshTokens',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefreshTokens
(
    RefreshTokenId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RefreshTokens PRIMARY KEY,
    UserId INT NOT NULL,
    TokenHash CHAR(64) NOT NULL,
    ExpiresDate DATETIME2(0) NOT NULL,
    RevokedDate DATETIME2(0) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_RefreshTokens_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RefreshTokens_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId)
);
END;
GO

IF OBJECT_ID(N'dbo.PasswordResetCodes',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetCodes
(
    PasswordResetCodeId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PasswordResetCodes PRIMARY KEY,
    UserId INT NOT NULL,
    CodeHash CHAR(64) NOT NULL,
    ExpiresDate DATETIME2(0) NOT NULL,
    UsedDate DATETIME2(0) NULL,
    CreatedBy INT NULL, CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_PasswordResetCodes_CreatedDate DEFAULT(SYSUTCDATETIME()),
    UpdatedBy INT NULL, UpdatedDate DATETIME2(0) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_PasswordResetCodes_IsDeleted DEFAULT(0),
    DeletedBy INT NULL, DeletedDate DATETIME2(0) NULL,
    CONSTRAINT FK_PasswordResetCodes_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId)
);
END;
GO



/* Restaurant operating details required by RestaurantsController. */
IF COL_LENGTH(N'dbo.Restaurants',N'OpeningTime') IS NULL
    ALTER TABLE dbo.Restaurants ADD OpeningTime TIME(0) NULL;
IF COL_LENGTH(N'dbo.Restaurants',N'ClosingTime') IS NULL
    ALTER TABLE dbo.Restaurants ADD ClosingTime TIME(0) NULL;
IF COL_LENGTH(N'dbo.Restaurants',N'OperatingDaysJson') IS NULL
    ALTER TABLE dbo.Restaurants ADD OperatingDaysJson NVARCHAR(MAX) NULL;
GO

/* Multi-tenant roles: system roles are global; custom roles belong to a restaurant. */
IF COL_LENGTH(N'dbo.Roles',N'RestaurantId') IS NULL
    ALTER TABLE dbo.Roles ADD RestaurantId INT NULL;
IF EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.Roles') AND name=N'UQ_Roles_RoleName')
    ALTER TABLE dbo.Roles DROP CONSTRAINT UQ_Roles_RoleName;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Roles') AND name=N'FK_Roles_Restaurants')
    ALTER TABLE dbo.Roles WITH CHECK ADD CONSTRAINT FK_Roles_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Roles') AND name=N'UX_Roles_System_RoleName')
    CREATE UNIQUE INDEX UX_Roles_System_RoleName ON dbo.Roles(RoleName) WHERE IsSystemRole=1 AND IsDeleted=0 AND RestaurantId IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Roles') AND name=N'UX_Roles_Restaurant_RoleName')
    CREATE UNIQUE INDEX UX_Roles_Restaurant_RoleName ON dbo.Roles(RestaurantId,RoleName) WHERE RestaurantId IS NOT NULL AND IsDeleted=0;
GO

/* Full schema contract: validate every expected base column and SQL type before API procedures are installed. */
DECLARE @ExpectedSchema TABLE
(
    TableName SYSNAME NOT NULL,
    ColumnName SYSNAME NOT NULL,
    ExpectedType SYSNAME NOT NULL
);
INSERT @ExpectedSchema(TableName,ColumnName,ExpectedType)
VALUES
(N'Users',N'UserId',N'int'),
(N'Users',N'FullName',N'nvarchar'),
(N'Users',N'Email',N'nvarchar'),
(N'Users',N'MobileNumber',N'nvarchar'),
(N'Users',N'PasswordHash',N'nvarchar'),
(N'Users',N'IsEmailVerified',N'bit'),
(N'Users',N'IsActive',N'bit'),
(N'Users',N'CreatedBy',N'int'),
(N'Users',N'CreatedDate',N'datetime2'),
(N'Users',N'UpdatedBy',N'int'),
(N'Users',N'UpdatedDate',N'datetime2'),
(N'Users',N'IsDeleted',N'bit'),
(N'Users',N'DeletedBy',N'int'),
(N'Users',N'DeletedDate',N'datetime2'),
(N'Roles',N'RoleId',N'int'),
(N'Roles',N'RoleName',N'nvarchar'),
(N'Roles',N'Description',N'nvarchar'),
(N'Roles',N'IsSystemRole',N'bit'),
(N'Roles',N'CreatedBy',N'int'),
(N'Roles',N'CreatedDate',N'datetime2'),
(N'Roles',N'UpdatedBy',N'int'),
(N'Roles',N'UpdatedDate',N'datetime2'),
(N'Roles',N'IsDeleted',N'bit'),
(N'Roles',N'DeletedBy',N'int'),
(N'Roles',N'DeletedDate',N'datetime2'),
(N'Permissions',N'PermissionId',N'int'),
(N'Permissions',N'PermissionCode',N'nvarchar'),
(N'Permissions',N'PermissionName',N'nvarchar'),
(N'Permissions',N'ModuleName',N'nvarchar'),
(N'Permissions',N'CreatedBy',N'int'),
(N'Permissions',N'CreatedDate',N'datetime2'),
(N'Permissions',N'UpdatedBy',N'int'),
(N'Permissions',N'UpdatedDate',N'datetime2'),
(N'Permissions',N'IsDeleted',N'bit'),
(N'Permissions',N'DeletedBy',N'int'),
(N'Permissions',N'DeletedDate',N'datetime2'),
(N'RolePermissions',N'RolePermissionId',N'int'),
(N'RolePermissions',N'RoleId',N'int'),
(N'RolePermissions',N'PermissionId',N'int'),
(N'RolePermissions',N'CreatedBy',N'int'),
(N'RolePermissions',N'CreatedDate',N'datetime2'),
(N'RolePermissions',N'UpdatedBy',N'int'),
(N'RolePermissions',N'UpdatedDate',N'datetime2'),
(N'RolePermissions',N'IsDeleted',N'bit'),
(N'RolePermissions',N'DeletedBy',N'int'),
(N'RolePermissions',N'DeletedDate',N'datetime2'),
(N'Restaurants',N'RestaurantId',N'int'),
(N'Restaurants',N'RestaurantName',N'nvarchar'),
(N'Restaurants',N'RestaurantCode',N'nvarchar'),
(N'Restaurants',N'Email',N'nvarchar'),
(N'Restaurants',N'PhoneNumber',N'nvarchar'),
(N'Restaurants',N'AddressLine1',N'nvarchar'),
(N'Restaurants',N'AddressLine2',N'nvarchar'),
(N'Restaurants',N'City',N'nvarchar'),
(N'Restaurants',N'State',N'nvarchar'),
(N'Restaurants',N'PostalCode',N'nvarchar'),
(N'Restaurants',N'Country',N'nvarchar'),
(N'Restaurants',N'TimeZoneId',N'nvarchar'),
(N'Restaurants',N'LogoUrl',N'nvarchar'),
(N'Restaurants',N'IsActive',N'bit'),
(N'Restaurants',N'CreatedBy',N'int'),
(N'Restaurants',N'CreatedDate',N'datetime2'),
(N'Restaurants',N'UpdatedBy',N'int'),
(N'Restaurants',N'UpdatedDate',N'datetime2'),
(N'Restaurants',N'IsDeleted',N'bit'),
(N'Restaurants',N'DeletedBy',N'int'),
(N'Restaurants',N'DeletedDate',N'datetime2'),
(N'UserRestaurants',N'UserRestaurantId',N'int'),
(N'UserRestaurants',N'UserId',N'int'),
(N'UserRestaurants',N'RestaurantId',N'int'),
(N'UserRestaurants',N'RoleId',N'int'),
(N'UserRestaurants',N'IsDefaultRestaurant',N'bit'),
(N'UserRestaurants',N'JoinedDate',N'datetime2'),
(N'UserRestaurants',N'CreatedBy',N'int'),
(N'UserRestaurants',N'CreatedDate',N'datetime2'),
(N'UserRestaurants',N'UpdatedBy',N'int'),
(N'UserRestaurants',N'UpdatedDate',N'datetime2'),
(N'UserRestaurants',N'IsDeleted',N'bit'),
(N'UserRestaurants',N'DeletedBy',N'int'),
(N'UserRestaurants',N'DeletedDate',N'datetime2'),
(N'SubscriptionPlans',N'SubscriptionPlanId',N'int'),
(N'SubscriptionPlans',N'PlanCode',N'nvarchar'),
(N'SubscriptionPlans',N'PlanName',N'nvarchar'),
(N'SubscriptionPlans',N'Description',N'nvarchar'),
(N'SubscriptionPlans',N'MonthlyPrice',N'decimal'),
(N'SubscriptionPlans',N'QuarterlyPrice',N'decimal'),
(N'SubscriptionPlans',N'YearlyPrice',N'decimal'),
(N'SubscriptionPlans',N'TrialDays',N'int'),
(N'SubscriptionPlans',N'FeaturesJson',N'nvarchar'),
(N'SubscriptionPlans',N'IsActive',N'bit'),
(N'SubscriptionPlans',N'SortOrder',N'int'),
(N'SubscriptionPlans',N'CreatedBy',N'int'),
(N'SubscriptionPlans',N'CreatedDate',N'datetime2'),
(N'SubscriptionPlans',N'UpdatedBy',N'int'),
(N'SubscriptionPlans',N'UpdatedDate',N'datetime2'),
(N'SubscriptionPlans',N'IsDeleted',N'bit'),
(N'SubscriptionPlans',N'DeletedBy',N'int'),
(N'SubscriptionPlans',N'DeletedDate',N'datetime2'),
(N'Subscriptions',N'SubscriptionId',N'int'),
(N'Subscriptions',N'RestaurantId',N'int'),
(N'Subscriptions',N'SubscriptionPlanId',N'int'),
(N'Subscriptions',N'StartsDate',N'datetime2'),
(N'Subscriptions',N'EndDate',N'datetime2'),
(N'Subscriptions',N'Status',N'nvarchar'),
(N'Subscriptions',N'BillingCycle',N'nvarchar'),
(N'Subscriptions',N'Amount',N'decimal'),
(N'Subscriptions',N'AutoRenew',N'bit'),
(N'Subscriptions',N'CreatedBy',N'int'),
(N'Subscriptions',N'CreatedDate',N'datetime2'),
(N'Subscriptions',N'UpdatedBy',N'int'),
(N'Subscriptions',N'UpdatedDate',N'datetime2'),
(N'Subscriptions',N'IsDeleted',N'bit'),
(N'Subscriptions',N'DeletedBy',N'int'),
(N'Subscriptions',N'DeletedDate',N'datetime2'),
(N'SubscriptionAudit',N'SubscriptionAuditId',N'int'),
(N'SubscriptionAudit',N'SubscriptionId',N'int'),
(N'SubscriptionAudit',N'RestaurantId',N'int'),
(N'SubscriptionAudit',N'ActionType',N'nvarchar'),
(N'SubscriptionAudit',N'OldValuesJson',N'nvarchar'),
(N'SubscriptionAudit',N'NewValuesJson',N'nvarchar'),
(N'SubscriptionAudit',N'ActionDate',N'datetime2'),
(N'SubscriptionAudit',N'CreatedBy',N'int'),
(N'SubscriptionAudit',N'CreatedDate',N'datetime2'),
(N'SubscriptionAudit',N'UpdatedBy',N'int'),
(N'SubscriptionAudit',N'UpdatedDate',N'datetime2'),
(N'SubscriptionAudit',N'IsDeleted',N'bit'),
(N'SubscriptionAudit',N'DeletedBy',N'int'),
(N'SubscriptionAudit',N'DeletedDate',N'datetime2'),
(N'RestaurantSettings',N'RestaurantSettingId',N'int'),
(N'RestaurantSettings',N'RestaurantId',N'int'),
(N'RestaurantSettings',N'SettingKey',N'nvarchar'),
(N'RestaurantSettings',N'SettingValue',N'nvarchar'),
(N'RestaurantSettings',N'CreatedBy',N'int'),
(N'RestaurantSettings',N'CreatedDate',N'datetime2'),
(N'RestaurantSettings',N'UpdatedBy',N'int'),
(N'RestaurantSettings',N'UpdatedDate',N'datetime2'),
(N'RestaurantSettings',N'IsDeleted',N'bit'),
(N'RestaurantSettings',N'DeletedBy',N'int'),
(N'RestaurantSettings',N'DeletedDate',N'datetime2'),
(N'Categories',N'CategoryId',N'int'),
(N'Categories',N'RestaurantId',N'int'),
(N'Categories',N'CategoryName',N'nvarchar'),
(N'Categories',N'Description',N'nvarchar'),
(N'Categories',N'SortOrder',N'int'),
(N'Categories',N'IsActive',N'bit'),
(N'Categories',N'CreatedBy',N'int'),
(N'Categories',N'CreatedDate',N'datetime2'),
(N'Categories',N'UpdatedBy',N'int'),
(N'Categories',N'UpdatedDate',N'datetime2'),
(N'Categories',N'IsDeleted',N'bit'),
(N'Categories',N'DeletedBy',N'int'),
(N'Categories',N'DeletedDate',N'datetime2'),
(N'Products',N'ProductId',N'int'),
(N'Products',N'RestaurantId',N'int'),
(N'Products',N'CategoryId',N'int'),
(N'Products',N'ProductName',N'nvarchar'),
(N'Products',N'Description',N'nvarchar'),
(N'Products',N'SKU',N'nvarchar'),
(N'Products',N'Price',N'decimal'),
(N'Products',N'ImageUrl',N'nvarchar'),
(N'Products',N'IsAvailable',N'bit'),
(N'Products',N'CreatedBy',N'int'),
(N'Products',N'CreatedDate',N'datetime2'),
(N'Products',N'UpdatedBy',N'int'),
(N'Products',N'UpdatedDate',N'datetime2'),
(N'Products',N'IsDeleted',N'bit'),
(N'Products',N'DeletedBy',N'int'),
(N'Products',N'DeletedDate',N'datetime2'),
(N'Floors',N'FloorId',N'int'),
(N'Floors',N'RestaurantId',N'int'),
(N'Floors',N'FloorName',N'nvarchar'),
(N'Floors',N'SortOrder',N'int'),
(N'Floors',N'IsActive',N'bit'),
(N'Floors',N'CreatedBy',N'int'),
(N'Floors',N'CreatedDate',N'datetime2'),
(N'Floors',N'UpdatedBy',N'int'),
(N'Floors',N'UpdatedDate',N'datetime2'),
(N'Floors',N'IsDeleted',N'bit'),
(N'Floors',N'DeletedBy',N'int'),
(N'Floors',N'DeletedDate',N'datetime2'),
(N'RestaurantTables',N'RestaurantTableId',N'int'),
(N'RestaurantTables',N'RestaurantId',N'int'),
(N'RestaurantTables',N'FloorId',N'int'),
(N'RestaurantTables',N'TableName',N'nvarchar'),
(N'RestaurantTables',N'Capacity',N'int'),
(N'RestaurantTables',N'TableStatus',N'nvarchar'),
(N'RestaurantTables',N'CreatedBy',N'int'),
(N'RestaurantTables',N'CreatedDate',N'datetime2'),
(N'RestaurantTables',N'UpdatedBy',N'int'),
(N'RestaurantTables',N'UpdatedDate',N'datetime2'),
(N'RestaurantTables',N'IsDeleted',N'bit'),
(N'RestaurantTables',N'DeletedBy',N'int'),
(N'RestaurantTables',N'DeletedDate',N'datetime2'),
(N'Orders',N'OrderId',N'int'),
(N'Orders',N'RestaurantId',N'int'),
(N'Orders',N'OrderNumber',N'nvarchar'),
(N'Orders',N'OrderType',N'nvarchar'),
(N'Orders',N'RestaurantTableId',N'int'),
(N'Orders',N'CustomerName',N'nvarchar'),
(N'Orders',N'CustomerMobile',N'nvarchar'),
(N'Orders',N'Subtotal',N'decimal'),
(N'Orders',N'DiscountAmount',N'decimal'),
(N'Orders',N'TaxAmount',N'decimal'),
(N'Orders',N'ServiceCharge',N'decimal'),
(N'Orders',N'TotalAmount',N'decimal'),
(N'Orders',N'OrderStatus',N'nvarchar'),
(N'Orders',N'PaymentStatus',N'nvarchar'),
(N'Orders',N'Notes',N'nvarchar'),
(N'Orders',N'CreatedBy',N'int'),
(N'Orders',N'CreatedDate',N'datetime2'),
(N'Orders',N'UpdatedBy',N'int'),
(N'Orders',N'UpdatedDate',N'datetime2'),
(N'Orders',N'IsDeleted',N'bit'),
(N'Orders',N'DeletedBy',N'int'),
(N'Orders',N'DeletedDate',N'datetime2'),
(N'OrderItems',N'OrderItemId',N'int'),
(N'OrderItems',N'RestaurantId',N'int'),
(N'OrderItems',N'OrderId',N'int'),
(N'OrderItems',N'ProductId',N'int'),
(N'OrderItems',N'ProductName',N'nvarchar'),
(N'OrderItems',N'Quantity',N'decimal'),
(N'OrderItems',N'UnitPrice',N'decimal'),
(N'OrderItems',N'DiscountAmount',N'decimal'),
(N'OrderItems',N'LineTotal',N'decimal'),
(N'OrderItems',N'Notes',N'nvarchar'),
(N'OrderItems',N'CreatedBy',N'int'),
(N'OrderItems',N'CreatedDate',N'datetime2'),
(N'OrderItems',N'UpdatedBy',N'int'),
(N'OrderItems',N'UpdatedDate',N'datetime2'),
(N'OrderItems',N'IsDeleted',N'bit'),
(N'OrderItems',N'DeletedBy',N'int'),
(N'OrderItems',N'DeletedDate',N'datetime2'),
(N'Bills',N'BillId',N'int'),
(N'Bills',N'RestaurantId',N'int'),
(N'Bills',N'OrderId',N'int'),
(N'Bills',N'InvoiceNumber',N'nvarchar'),
(N'Bills',N'Subtotal',N'decimal'),
(N'Bills',N'DiscountAmount',N'decimal'),
(N'Bills',N'TaxAmount',N'decimal'),
(N'Bills',N'TotalAmount',N'decimal'),
(N'Bills',N'AmountPaid',N'decimal'),
(N'Bills',N'BillStatus',N'nvarchar'),
(N'Bills',N'CreatedBy',N'int'),
(N'Bills',N'CreatedDate',N'datetime2'),
(N'Bills',N'UpdatedBy',N'int'),
(N'Bills',N'UpdatedDate',N'datetime2'),
(N'Bills',N'IsDeleted',N'bit'),
(N'Bills',N'DeletedBy',N'int'),
(N'Bills',N'DeletedDate',N'datetime2'),
(N'Payments',N'PaymentId',N'int'),
(N'Payments',N'RestaurantId',N'int'),
(N'Payments',N'OrderId',N'int'),
(N'Payments',N'BillId',N'int'),
(N'Payments',N'PaymentReference',N'nvarchar'),
(N'Payments',N'PaymentMethod',N'nvarchar'),
(N'Payments',N'Amount',N'decimal'),
(N'Payments',N'PaymentStatus',N'nvarchar'),
(N'Payments',N'PaidDate',N'datetime2'),
(N'Payments',N'Notes',N'nvarchar'),
(N'Payments',N'CreatedBy',N'int'),
(N'Payments',N'CreatedDate',N'datetime2'),
(N'Payments',N'UpdatedBy',N'int'),
(N'Payments',N'UpdatedDate',N'datetime2'),
(N'Payments',N'IsDeleted',N'bit'),
(N'Payments',N'DeletedBy',N'int'),
(N'Payments',N'DeletedDate',N'datetime2'),
(N'KitchenTickets',N'KitchenTicketId',N'int'),
(N'KitchenTickets',N'RestaurantId',N'int'),
(N'KitchenTickets',N'OrderId',N'int'),
(N'KitchenTickets',N'TicketNumber',N'nvarchar'),
(N'KitchenTickets',N'TicketStatus',N'nvarchar'),
(N'KitchenTickets',N'StartedDate',N'datetime2'),
(N'KitchenTickets',N'CompletedDate',N'datetime2'),
(N'KitchenTickets',N'Notes',N'nvarchar'),
(N'KitchenTickets',N'CreatedBy',N'int'),
(N'KitchenTickets',N'CreatedDate',N'datetime2'),
(N'KitchenTickets',N'UpdatedBy',N'int'),
(N'KitchenTickets',N'UpdatedDate',N'datetime2'),
(N'KitchenTickets',N'IsDeleted',N'bit'),
(N'KitchenTickets',N'DeletedBy',N'int'),
(N'KitchenTickets',N'DeletedDate',N'datetime2'),
(N'Reservations',N'ReservationId',N'int'),
(N'Reservations',N'RestaurantId',N'int'),
(N'Reservations',N'RestaurantTableId',N'int'),
(N'Reservations',N'GuestName',N'nvarchar'),
(N'Reservations',N'MobileNumber',N'nvarchar'),
(N'Reservations',N'GuestEmail',N'nvarchar'),
(N'Reservations',N'ReservationDate',N'date'),
(N'Reservations',N'ReservationTime',N'time'),
(N'Reservations',N'GuestCount',N'int'),
(N'Reservations',N'ReservationStatus',N'nvarchar'),
(N'Reservations',N'SpecialRequest',N'nvarchar'),
(N'Reservations',N'CreatedBy',N'int'),
(N'Reservations',N'CreatedDate',N'datetime2'),
(N'Reservations',N'UpdatedBy',N'int'),
(N'Reservations',N'UpdatedDate',N'datetime2'),
(N'Reservations',N'IsDeleted',N'bit'),
(N'Reservations',N'DeletedBy',N'int'),
(N'Reservations',N'DeletedDate',N'datetime2'),
(N'InventoryCategories',N'InventoryCategoryId',N'int'),
(N'InventoryCategories',N'RestaurantId',N'int'),
(N'InventoryCategories',N'CategoryName',N'nvarchar'),
(N'InventoryCategories',N'CreatedBy',N'int'),
(N'InventoryCategories',N'CreatedDate',N'datetime2'),
(N'InventoryCategories',N'UpdatedBy',N'int'),
(N'InventoryCategories',N'UpdatedDate',N'datetime2'),
(N'InventoryCategories',N'IsDeleted',N'bit'),
(N'InventoryCategories',N'DeletedBy',N'int'),
(N'InventoryCategories',N'DeletedDate',N'datetime2'),
(N'InventoryItems',N'InventoryItemId',N'int'),
(N'InventoryItems',N'RestaurantId',N'int'),
(N'InventoryItems',N'InventoryCategoryId',N'int'),
(N'InventoryItems',N'ItemName',N'nvarchar'),
(N'InventoryItems',N'SKU',N'nvarchar'),
(N'InventoryItems',N'UnitName',N'nvarchar'),
(N'InventoryItems',N'CurrentStock',N'decimal'),
(N'InventoryItems',N'ReorderLevel',N'decimal'),
(N'InventoryItems',N'CostPrice',N'decimal'),
(N'InventoryItems',N'IsActive',N'bit'),
(N'InventoryItems',N'CreatedBy',N'int'),
(N'InventoryItems',N'CreatedDate',N'datetime2'),
(N'InventoryItems',N'UpdatedBy',N'int'),
(N'InventoryItems',N'UpdatedDate',N'datetime2'),
(N'InventoryItems',N'IsDeleted',N'bit'),
(N'InventoryItems',N'DeletedBy',N'int'),
(N'InventoryItems',N'DeletedDate',N'datetime2'),
(N'StockMovements',N'StockMovementId',N'int'),
(N'StockMovements',N'RestaurantId',N'int'),
(N'StockMovements',N'InventoryItemId',N'int'),
(N'StockMovements',N'MovementType',N'nvarchar'),
(N'StockMovements',N'Quantity',N'decimal'),
(N'StockMovements',N'UnitCost',N'decimal'),
(N'StockMovements',N'ReferenceNumber',N'nvarchar'),
(N'StockMovements',N'Notes',N'nvarchar'),
(N'StockMovements',N'MovementDate',N'datetime2'),
(N'StockMovements',N'CreatedBy',N'int'),
(N'StockMovements',N'CreatedDate',N'datetime2'),
(N'StockMovements',N'UpdatedBy',N'int'),
(N'StockMovements',N'UpdatedDate',N'datetime2'),
(N'StockMovements',N'IsDeleted',N'bit'),
(N'StockMovements',N'DeletedBy',N'int'),
(N'StockMovements',N'DeletedDate',N'datetime2'),
(N'Suppliers',N'SupplierId',N'int'),
(N'Suppliers',N'RestaurantId',N'int'),
(N'Suppliers',N'SupplierName',N'nvarchar'),
(N'Suppliers',N'ContactPerson',N'nvarchar'),
(N'Suppliers',N'MobileNumber',N'nvarchar'),
(N'Suppliers',N'Email',N'nvarchar'),
(N'Suppliers',N'Address',N'nvarchar'),
(N'Suppliers',N'TaxRegistrationNumber',N'nvarchar'),
(N'Suppliers',N'CreatedBy',N'int'),
(N'Suppliers',N'CreatedDate',N'datetime2'),
(N'Suppliers',N'UpdatedBy',N'int'),
(N'Suppliers',N'UpdatedDate',N'datetime2'),
(N'Suppliers',N'IsDeleted',N'bit'),
(N'Suppliers',N'DeletedBy',N'int'),
(N'Suppliers',N'DeletedDate',N'datetime2'),
(N'PurchaseOrders',N'PurchaseOrderId',N'int'),
(N'PurchaseOrders',N'RestaurantId',N'int'),
(N'PurchaseOrders',N'SupplierId',N'int'),
(N'PurchaseOrders',N'PurchaseOrderNumber',N'nvarchar'),
(N'PurchaseOrders',N'PurchaseDate',N'date'),
(N'PurchaseOrders',N'Subtotal',N'decimal'),
(N'PurchaseOrders',N'TaxAmount',N'decimal'),
(N'PurchaseOrders',N'TotalAmount',N'decimal'),
(N'PurchaseOrders',N'PurchaseStatus',N'nvarchar'),
(N'PurchaseOrders',N'Notes',N'nvarchar'),
(N'PurchaseOrders',N'CreatedBy',N'int'),
(N'PurchaseOrders',N'CreatedDate',N'datetime2'),
(N'PurchaseOrders',N'UpdatedBy',N'int'),
(N'PurchaseOrders',N'UpdatedDate',N'datetime2'),
(N'PurchaseOrders',N'IsDeleted',N'bit'),
(N'PurchaseOrders',N'DeletedBy',N'int'),
(N'PurchaseOrders',N'DeletedDate',N'datetime2'),
(N'PurchaseOrderItems',N'PurchaseOrderItemId',N'int'),
(N'PurchaseOrderItems',N'RestaurantId',N'int'),
(N'PurchaseOrderItems',N'PurchaseOrderId',N'int'),
(N'PurchaseOrderItems',N'InventoryItemId',N'int'),
(N'PurchaseOrderItems',N'Quantity',N'decimal'),
(N'PurchaseOrderItems',N'UnitCost',N'decimal'),
(N'PurchaseOrderItems',N'LineTotal',N'decimal'),
(N'PurchaseOrderItems',N'ReceivedQuantity',N'decimal'),
(N'PurchaseOrderItems',N'CreatedBy',N'int'),
(N'PurchaseOrderItems',N'CreatedDate',N'datetime2'),
(N'PurchaseOrderItems',N'UpdatedBy',N'int'),
(N'PurchaseOrderItems',N'UpdatedDate',N'datetime2'),
(N'PurchaseOrderItems',N'IsDeleted',N'bit'),
(N'PurchaseOrderItems',N'DeletedBy',N'int'),
(N'PurchaseOrderItems',N'DeletedDate',N'datetime2'),
(N'SupportTickets',N'SupportTicketId',N'int'),
(N'SupportTickets',N'RestaurantId',N'int'),
(N'SupportTickets',N'Subject',N'nvarchar'),
(N'SupportTickets',N'Description',N'nvarchar'),
(N'SupportTickets',N'Priority',N'nvarchar'),
(N'SupportTickets',N'TicketStatus',N'nvarchar'),
(N'SupportTickets',N'AssignedToUserId',N'int'),
(N'SupportTickets',N'CreatedBy',N'int'),
(N'SupportTickets',N'CreatedDate',N'datetime2'),
(N'SupportTickets',N'UpdatedBy',N'int'),
(N'SupportTickets',N'UpdatedDate',N'datetime2'),
(N'SupportTickets',N'IsDeleted',N'bit'),
(N'SupportTickets',N'DeletedBy',N'int'),
(N'SupportTickets',N'DeletedDate',N'datetime2'),
(N'SupportTicketMessages',N'SupportTicketMessageId',N'int'),
(N'SupportTicketMessages',N'SupportTicketId',N'int'),
(N'SupportTicketMessages',N'MessageText',N'nvarchar'),
(N'SupportTicketMessages',N'IsInternal',N'bit'),
(N'SupportTicketMessages',N'CreatedBy',N'int'),
(N'SupportTicketMessages',N'CreatedDate',N'datetime2'),
(N'SupportTicketMessages',N'UpdatedBy',N'int'),
(N'SupportTicketMessages',N'UpdatedDate',N'datetime2'),
(N'SupportTicketMessages',N'IsDeleted',N'bit'),
(N'SupportTicketMessages',N'DeletedBy',N'int'),
(N'SupportTicketMessages',N'DeletedDate',N'datetime2'),
(N'AuditLogs',N'AuditLogId',N'int'),
(N'AuditLogs',N'RestaurantId',N'int'),
(N'AuditLogs',N'UserId',N'int'),
(N'AuditLogs',N'EntityName',N'nvarchar'),
(N'AuditLogs',N'EntityId',N'int'),
(N'AuditLogs',N'ActionName',N'nvarchar'),
(N'AuditLogs',N'OldValuesJson',N'nvarchar'),
(N'AuditLogs',N'NewValuesJson',N'nvarchar'),
(N'AuditLogs',N'IpAddress',N'nvarchar'),
(N'AuditLogs',N'CreatedBy',N'int'),
(N'AuditLogs',N'CreatedDate',N'datetime2'),
(N'AuditLogs',N'UpdatedBy',N'int'),
(N'AuditLogs',N'UpdatedDate',N'datetime2'),
(N'AuditLogs',N'IsDeleted',N'bit'),
(N'AuditLogs',N'DeletedBy',N'int'),
(N'AuditLogs',N'DeletedDate',N'datetime2'),
(N'RefreshTokens',N'RefreshTokenId',N'int'),
(N'RefreshTokens',N'UserId',N'int'),
(N'RefreshTokens',N'TokenHash',N'char'),
(N'RefreshTokens',N'ExpiresDate',N'datetime2'),
(N'RefreshTokens',N'RevokedDate',N'datetime2'),
(N'RefreshTokens',N'CreatedBy',N'int'),
(N'RefreshTokens',N'CreatedDate',N'datetime2'),
(N'RefreshTokens',N'UpdatedBy',N'int'),
(N'RefreshTokens',N'UpdatedDate',N'datetime2'),
(N'RefreshTokens',N'IsDeleted',N'bit'),
(N'RefreshTokens',N'DeletedBy',N'int'),
(N'RefreshTokens',N'DeletedDate',N'datetime2'),
(N'PasswordResetCodes',N'PasswordResetCodeId',N'int'),
(N'PasswordResetCodes',N'UserId',N'int'),
(N'PasswordResetCodes',N'CodeHash',N'char'),
(N'PasswordResetCodes',N'ExpiresDate',N'datetime2'),
(N'PasswordResetCodes',N'UsedDate',N'datetime2'),
(N'PasswordResetCodes',N'CreatedBy',N'int'),
(N'PasswordResetCodes',N'CreatedDate',N'datetime2'),
(N'PasswordResetCodes',N'UpdatedBy',N'int'),
(N'PasswordResetCodes',N'UpdatedDate',N'datetime2'),
(N'PasswordResetCodes',N'IsDeleted',N'bit'),
(N'PasswordResetCodes',N'DeletedBy',N'int'),
(N'PasswordResetCodes',N'DeletedDate',N'datetime2'),
(N'Roles',N'RestaurantId',N'int'),
(N'Restaurants',N'OpeningTime',N'time'),
(N'Restaurants',N'ClosingTime',N'time'),
(N'Restaurants',N'OperatingDaysJson',N'nvarchar'),
(N'Restaurants',N'RestaurantNameNormalized',N'nvarchar');

IF EXISTS
(
    SELECT 1
    FROM @ExpectedSchema e
    LEFT JOIN sys.columns c
      ON c.object_id=OBJECT_ID(N'dbo.'+e.TableName)
     AND c.name=e.ColumnName
    WHERE c.column_id IS NULL
       OR TYPE_NAME(c.user_type_id)<>e.ExpectedType
)
BEGIN
    SELECT e.TableName,e.ColumnName,e.ExpectedType,
           TYPE_NAME(c.user_type_id) AS ActualType,
           CASE WHEN OBJECT_ID(N'dbo.'+e.TableName,N'U') IS NULL THEN N'MISSING TABLE'
                WHEN c.column_id IS NULL THEN N'MISSING COLUMN'
                ELSE N'TYPE MISMATCH' END AS Problem
    FROM @ExpectedSchema e
    LEFT JOIN sys.columns c
      ON c.object_id=OBJECT_ID(N'dbo.'+e.TableName)
     AND c.name=e.ColumnName
    WHERE c.column_id IS NULL
       OR TYPE_NAME(c.user_type_id)<>e.ExpectedType;

    THROW 51030,'Existing swapDigitDb does not match the complete INT table-column contract. No API procedures were installed after this check.',1;
END;
GO

/* ============================================================================
   09. STANDARD AUDIT USER FOREIGN KEYS
   Added after all tables exist (including Users) to avoid creation-order issues.
============================================================================ */

/* Add standard audit-user foreign keys with explicit, repeatable DDL. */
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Users') AND name=N'FK_Users_CreatedBy')
    ALTER TABLE dbo.Users WITH CHECK ADD CONSTRAINT FK_Users_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Users') AND name=N'FK_Users_UpdatedBy')
    ALTER TABLE dbo.Users WITH CHECK ADD CONSTRAINT FK_Users_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Users') AND name=N'FK_Users_DeletedBy')
    ALTER TABLE dbo.Users WITH CHECK ADD CONSTRAINT FK_Users_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Roles') AND name=N'FK_Roles_CreatedBy')
    ALTER TABLE dbo.Roles WITH CHECK ADD CONSTRAINT FK_Roles_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Roles') AND name=N'FK_Roles_UpdatedBy')
    ALTER TABLE dbo.Roles WITH CHECK ADD CONSTRAINT FK_Roles_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Roles') AND name=N'FK_Roles_DeletedBy')
    ALTER TABLE dbo.Roles WITH CHECK ADD CONSTRAINT FK_Roles_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Permissions') AND name=N'FK_Permissions_CreatedBy')
    ALTER TABLE dbo.Permissions WITH CHECK ADD CONSTRAINT FK_Permissions_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Permissions') AND name=N'FK_Permissions_UpdatedBy')
    ALTER TABLE dbo.Permissions WITH CHECK ADD CONSTRAINT FK_Permissions_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Permissions') AND name=N'FK_Permissions_DeletedBy')
    ALTER TABLE dbo.Permissions WITH CHECK ADD CONSTRAINT FK_Permissions_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RolePermissions') AND name=N'FK_RolePermissions_CreatedBy')
    ALTER TABLE dbo.RolePermissions WITH CHECK ADD CONSTRAINT FK_RolePermissions_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RolePermissions') AND name=N'FK_RolePermissions_UpdatedBy')
    ALTER TABLE dbo.RolePermissions WITH CHECK ADD CONSTRAINT FK_RolePermissions_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RolePermissions') AND name=N'FK_RolePermissions_DeletedBy')
    ALTER TABLE dbo.RolePermissions WITH CHECK ADD CONSTRAINT FK_RolePermissions_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Restaurants') AND name=N'FK_Restaurants_CreatedBy')
    ALTER TABLE dbo.Restaurants WITH CHECK ADD CONSTRAINT FK_Restaurants_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Restaurants') AND name=N'FK_Restaurants_UpdatedBy')
    ALTER TABLE dbo.Restaurants WITH CHECK ADD CONSTRAINT FK_Restaurants_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Restaurants') AND name=N'FK_Restaurants_DeletedBy')
    ALTER TABLE dbo.Restaurants WITH CHECK ADD CONSTRAINT FK_Restaurants_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.UserRestaurants') AND name=N'FK_UserRestaurants_CreatedBy')
    ALTER TABLE dbo.UserRestaurants WITH CHECK ADD CONSTRAINT FK_UserRestaurants_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.UserRestaurants') AND name=N'FK_UserRestaurants_UpdatedBy')
    ALTER TABLE dbo.UserRestaurants WITH CHECK ADD CONSTRAINT FK_UserRestaurants_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.UserRestaurants') AND name=N'FK_UserRestaurants_DeletedBy')
    ALTER TABLE dbo.UserRestaurants WITH CHECK ADD CONSTRAINT FK_UserRestaurants_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SubscriptionPlans') AND name=N'FK_SubscriptionPlans_CreatedBy')
    ALTER TABLE dbo.SubscriptionPlans WITH CHECK ADD CONSTRAINT FK_SubscriptionPlans_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SubscriptionPlans') AND name=N'FK_SubscriptionPlans_UpdatedBy')
    ALTER TABLE dbo.SubscriptionPlans WITH CHECK ADD CONSTRAINT FK_SubscriptionPlans_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SubscriptionPlans') AND name=N'FK_SubscriptionPlans_DeletedBy')
    ALTER TABLE dbo.SubscriptionPlans WITH CHECK ADD CONSTRAINT FK_SubscriptionPlans_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Subscriptions') AND name=N'FK_Subscriptions_CreatedBy')
    ALTER TABLE dbo.Subscriptions WITH CHECK ADD CONSTRAINT FK_Subscriptions_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Subscriptions') AND name=N'FK_Subscriptions_UpdatedBy')
    ALTER TABLE dbo.Subscriptions WITH CHECK ADD CONSTRAINT FK_Subscriptions_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Subscriptions') AND name=N'FK_Subscriptions_DeletedBy')
    ALTER TABLE dbo.Subscriptions WITH CHECK ADD CONSTRAINT FK_Subscriptions_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SubscriptionAudit') AND name=N'FK_SubscriptionAudit_CreatedBy')
    ALTER TABLE dbo.SubscriptionAudit WITH CHECK ADD CONSTRAINT FK_SubscriptionAudit_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SubscriptionAudit') AND name=N'FK_SubscriptionAudit_UpdatedBy')
    ALTER TABLE dbo.SubscriptionAudit WITH CHECK ADD CONSTRAINT FK_SubscriptionAudit_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SubscriptionAudit') AND name=N'FK_SubscriptionAudit_DeletedBy')
    ALTER TABLE dbo.SubscriptionAudit WITH CHECK ADD CONSTRAINT FK_SubscriptionAudit_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RestaurantSettings') AND name=N'FK_RestaurantSettings_CreatedBy')
    ALTER TABLE dbo.RestaurantSettings WITH CHECK ADD CONSTRAINT FK_RestaurantSettings_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RestaurantSettings') AND name=N'FK_RestaurantSettings_UpdatedBy')
    ALTER TABLE dbo.RestaurantSettings WITH CHECK ADD CONSTRAINT FK_RestaurantSettings_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RestaurantSettings') AND name=N'FK_RestaurantSettings_DeletedBy')
    ALTER TABLE dbo.RestaurantSettings WITH CHECK ADD CONSTRAINT FK_RestaurantSettings_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Categories') AND name=N'FK_Categories_CreatedBy')
    ALTER TABLE dbo.Categories WITH CHECK ADD CONSTRAINT FK_Categories_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Categories') AND name=N'FK_Categories_UpdatedBy')
    ALTER TABLE dbo.Categories WITH CHECK ADD CONSTRAINT FK_Categories_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Categories') AND name=N'FK_Categories_DeletedBy')
    ALTER TABLE dbo.Categories WITH CHECK ADD CONSTRAINT FK_Categories_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Products') AND name=N'FK_Products_CreatedBy')
    ALTER TABLE dbo.Products WITH CHECK ADD CONSTRAINT FK_Products_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Products') AND name=N'FK_Products_UpdatedBy')
    ALTER TABLE dbo.Products WITH CHECK ADD CONSTRAINT FK_Products_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Products') AND name=N'FK_Products_DeletedBy')
    ALTER TABLE dbo.Products WITH CHECK ADD CONSTRAINT FK_Products_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Floors') AND name=N'FK_Floors_CreatedBy')
    ALTER TABLE dbo.Floors WITH CHECK ADD CONSTRAINT FK_Floors_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Floors') AND name=N'FK_Floors_UpdatedBy')
    ALTER TABLE dbo.Floors WITH CHECK ADD CONSTRAINT FK_Floors_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Floors') AND name=N'FK_Floors_DeletedBy')
    ALTER TABLE dbo.Floors WITH CHECK ADD CONSTRAINT FK_Floors_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RestaurantTables') AND name=N'FK_RestaurantTables_CreatedBy')
    ALTER TABLE dbo.RestaurantTables WITH CHECK ADD CONSTRAINT FK_RestaurantTables_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RestaurantTables') AND name=N'FK_RestaurantTables_UpdatedBy')
    ALTER TABLE dbo.RestaurantTables WITH CHECK ADD CONSTRAINT FK_RestaurantTables_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RestaurantTables') AND name=N'FK_RestaurantTables_DeletedBy')
    ALTER TABLE dbo.RestaurantTables WITH CHECK ADD CONSTRAINT FK_RestaurantTables_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Orders') AND name=N'FK_Orders_CreatedBy')
    ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT FK_Orders_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Orders') AND name=N'FK_Orders_UpdatedBy')
    ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT FK_Orders_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Orders') AND name=N'FK_Orders_DeletedBy')
    ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT FK_Orders_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.OrderItems') AND name=N'FK_OrderItems_CreatedBy')
    ALTER TABLE dbo.OrderItems WITH CHECK ADD CONSTRAINT FK_OrderItems_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.OrderItems') AND name=N'FK_OrderItems_UpdatedBy')
    ALTER TABLE dbo.OrderItems WITH CHECK ADD CONSTRAINT FK_OrderItems_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.OrderItems') AND name=N'FK_OrderItems_DeletedBy')
    ALTER TABLE dbo.OrderItems WITH CHECK ADD CONSTRAINT FK_OrderItems_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Bills') AND name=N'FK_Bills_CreatedBy')
    ALTER TABLE dbo.Bills WITH CHECK ADD CONSTRAINT FK_Bills_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Bills') AND name=N'FK_Bills_UpdatedBy')
    ALTER TABLE dbo.Bills WITH CHECK ADD CONSTRAINT FK_Bills_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Bills') AND name=N'FK_Bills_DeletedBy')
    ALTER TABLE dbo.Bills WITH CHECK ADD CONSTRAINT FK_Bills_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Payments') AND name=N'FK_Payments_CreatedBy')
    ALTER TABLE dbo.Payments WITH CHECK ADD CONSTRAINT FK_Payments_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Payments') AND name=N'FK_Payments_UpdatedBy')
    ALTER TABLE dbo.Payments WITH CHECK ADD CONSTRAINT FK_Payments_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Payments') AND name=N'FK_Payments_DeletedBy')
    ALTER TABLE dbo.Payments WITH CHECK ADD CONSTRAINT FK_Payments_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.KitchenTickets') AND name=N'FK_KitchenTickets_CreatedBy')
    ALTER TABLE dbo.KitchenTickets WITH CHECK ADD CONSTRAINT FK_KitchenTickets_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.KitchenTickets') AND name=N'FK_KitchenTickets_UpdatedBy')
    ALTER TABLE dbo.KitchenTickets WITH CHECK ADD CONSTRAINT FK_KitchenTickets_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.KitchenTickets') AND name=N'FK_KitchenTickets_DeletedBy')
    ALTER TABLE dbo.KitchenTickets WITH CHECK ADD CONSTRAINT FK_KitchenTickets_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Reservations') AND name=N'FK_Reservations_CreatedBy')
    ALTER TABLE dbo.Reservations WITH CHECK ADD CONSTRAINT FK_Reservations_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Reservations') AND name=N'FK_Reservations_UpdatedBy')
    ALTER TABLE dbo.Reservations WITH CHECK ADD CONSTRAINT FK_Reservations_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Reservations') AND name=N'FK_Reservations_DeletedBy')
    ALTER TABLE dbo.Reservations WITH CHECK ADD CONSTRAINT FK_Reservations_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.InventoryCategories') AND name=N'FK_InventoryCategories_CreatedBy')
    ALTER TABLE dbo.InventoryCategories WITH CHECK ADD CONSTRAINT FK_InventoryCategories_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.InventoryCategories') AND name=N'FK_InventoryCategories_UpdatedBy')
    ALTER TABLE dbo.InventoryCategories WITH CHECK ADD CONSTRAINT FK_InventoryCategories_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.InventoryCategories') AND name=N'FK_InventoryCategories_DeletedBy')
    ALTER TABLE dbo.InventoryCategories WITH CHECK ADD CONSTRAINT FK_InventoryCategories_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.InventoryItems') AND name=N'FK_InventoryItems_CreatedBy')
    ALTER TABLE dbo.InventoryItems WITH CHECK ADD CONSTRAINT FK_InventoryItems_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.InventoryItems') AND name=N'FK_InventoryItems_UpdatedBy')
    ALTER TABLE dbo.InventoryItems WITH CHECK ADD CONSTRAINT FK_InventoryItems_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.InventoryItems') AND name=N'FK_InventoryItems_DeletedBy')
    ALTER TABLE dbo.InventoryItems WITH CHECK ADD CONSTRAINT FK_InventoryItems_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.StockMovements') AND name=N'FK_StockMovements_CreatedBy')
    ALTER TABLE dbo.StockMovements WITH CHECK ADD CONSTRAINT FK_StockMovements_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.StockMovements') AND name=N'FK_StockMovements_UpdatedBy')
    ALTER TABLE dbo.StockMovements WITH CHECK ADD CONSTRAINT FK_StockMovements_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.StockMovements') AND name=N'FK_StockMovements_DeletedBy')
    ALTER TABLE dbo.StockMovements WITH CHECK ADD CONSTRAINT FK_StockMovements_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Suppliers') AND name=N'FK_Suppliers_CreatedBy')
    ALTER TABLE dbo.Suppliers WITH CHECK ADD CONSTRAINT FK_Suppliers_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Suppliers') AND name=N'FK_Suppliers_UpdatedBy')
    ALTER TABLE dbo.Suppliers WITH CHECK ADD CONSTRAINT FK_Suppliers_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.Suppliers') AND name=N'FK_Suppliers_DeletedBy')
    ALTER TABLE dbo.Suppliers WITH CHECK ADD CONSTRAINT FK_Suppliers_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PurchaseOrders') AND name=N'FK_PurchaseOrders_CreatedBy')
    ALTER TABLE dbo.PurchaseOrders WITH CHECK ADD CONSTRAINT FK_PurchaseOrders_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PurchaseOrders') AND name=N'FK_PurchaseOrders_UpdatedBy')
    ALTER TABLE dbo.PurchaseOrders WITH CHECK ADD CONSTRAINT FK_PurchaseOrders_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PurchaseOrders') AND name=N'FK_PurchaseOrders_DeletedBy')
    ALTER TABLE dbo.PurchaseOrders WITH CHECK ADD CONSTRAINT FK_PurchaseOrders_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PurchaseOrderItems') AND name=N'FK_PurchaseOrderItems_CreatedBy')
    ALTER TABLE dbo.PurchaseOrderItems WITH CHECK ADD CONSTRAINT FK_PurchaseOrderItems_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PurchaseOrderItems') AND name=N'FK_PurchaseOrderItems_UpdatedBy')
    ALTER TABLE dbo.PurchaseOrderItems WITH CHECK ADD CONSTRAINT FK_PurchaseOrderItems_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PurchaseOrderItems') AND name=N'FK_PurchaseOrderItems_DeletedBy')
    ALTER TABLE dbo.PurchaseOrderItems WITH CHECK ADD CONSTRAINT FK_PurchaseOrderItems_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SupportTickets') AND name=N'FK_SupportTickets_CreatedBy')
    ALTER TABLE dbo.SupportTickets WITH CHECK ADD CONSTRAINT FK_SupportTickets_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SupportTickets') AND name=N'FK_SupportTickets_UpdatedBy')
    ALTER TABLE dbo.SupportTickets WITH CHECK ADD CONSTRAINT FK_SupportTickets_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SupportTickets') AND name=N'FK_SupportTickets_DeletedBy')
    ALTER TABLE dbo.SupportTickets WITH CHECK ADD CONSTRAINT FK_SupportTickets_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SupportTicketMessages') AND name=N'FK_SupportTicketMessages_CreatedBy')
    ALTER TABLE dbo.SupportTicketMessages WITH CHECK ADD CONSTRAINT FK_SupportTicketMessages_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SupportTicketMessages') AND name=N'FK_SupportTicketMessages_UpdatedBy')
    ALTER TABLE dbo.SupportTicketMessages WITH CHECK ADD CONSTRAINT FK_SupportTicketMessages_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.SupportTicketMessages') AND name=N'FK_SupportTicketMessages_DeletedBy')
    ALTER TABLE dbo.SupportTicketMessages WITH CHECK ADD CONSTRAINT FK_SupportTicketMessages_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.AuditLogs') AND name=N'FK_AuditLogs_CreatedBy')
    ALTER TABLE dbo.AuditLogs WITH CHECK ADD CONSTRAINT FK_AuditLogs_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.AuditLogs') AND name=N'FK_AuditLogs_UpdatedBy')
    ALTER TABLE dbo.AuditLogs WITH CHECK ADD CONSTRAINT FK_AuditLogs_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.AuditLogs') AND name=N'FK_AuditLogs_DeletedBy')
    ALTER TABLE dbo.AuditLogs WITH CHECK ADD CONSTRAINT FK_AuditLogs_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RefreshTokens') AND name=N'FK_RefreshTokens_CreatedBy')
    ALTER TABLE dbo.RefreshTokens WITH CHECK ADD CONSTRAINT FK_RefreshTokens_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RefreshTokens') AND name=N'FK_RefreshTokens_UpdatedBy')
    ALTER TABLE dbo.RefreshTokens WITH CHECK ADD CONSTRAINT FK_RefreshTokens_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.RefreshTokens') AND name=N'FK_RefreshTokens_DeletedBy')
    ALTER TABLE dbo.RefreshTokens WITH CHECK ADD CONSTRAINT FK_RefreshTokens_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PasswordResetCodes') AND name=N'FK_PasswordResetCodes_CreatedBy')
    ALTER TABLE dbo.PasswordResetCodes WITH CHECK ADD CONSTRAINT FK_PasswordResetCodes_CreatedBy FOREIGN KEY(CreatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PasswordResetCodes') AND name=N'FK_PasswordResetCodes_UpdatedBy')
    ALTER TABLE dbo.PasswordResetCodes WITH CHECK ADD CONSTRAINT FK_PasswordResetCodes_UpdatedBy FOREIGN KEY(UpdatedBy) REFERENCES dbo.Users(UserId);
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.PasswordResetCodes') AND name=N'FK_PasswordResetCodes_DeletedBy')
    ALTER TABLE dbo.PasswordResetCodes WITH CHECK ADD CONSTRAINT FK_PasswordResetCodes_DeletedBy FOREIGN KEY(DeletedBy) REFERENCES dbo.Users(UserId);
GO

GO


/* Stop rather than silently modifying existing duplicate account data. */
IF EXISTS(SELECT 1 FROM dbo.Users WHERE IsDeleted=0 GROUP BY Email HAVING COUNT_BIG(*)>1)
    THROW 51020,'Duplicate active email addresses exist in dbo.Users. Resolve duplicates before unique indexes.',1;
IF EXISTS(SELECT 1 FROM dbo.Users WHERE IsDeleted=0 AND MobileNumber IS NOT NULL GROUP BY MobileNumber HAVING COUNT_BIG(*)>1)
    THROW 51021,'Duplicate active mobile numbers exist in dbo.Users. Resolve duplicates before unique indexes.',1;
IF EXISTS(SELECT 1 FROM dbo.Restaurants WHERE IsDeleted=0 GROUP BY LOWER(LTRIM(RTRIM(RestaurantName))) HAVING COUNT_BIG(*)>1)
    THROW 51022,'Duplicate active restaurant names exist. Resolve duplicates before unique index.',1;
IF EXISTS(SELECT 1 FROM dbo.Restaurants WHERE IsDeleted=0 AND RestaurantCode IS NOT NULL GROUP BY RestaurantCode HAVING COUNT_BIG(*)>1)
    THROW 51023,'Duplicate active restaurant codes exist. Resolve duplicates before unique index.',1;
GO

/* ============================================================================
   10. INDEXES FOR TENANT FILTERS, FK JOINS & COMMON LOOKUPS
============================================================================ */

IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Users') AND name=N'UX_Users_Email_Active')
BEGIN
    CREATE UNIQUE INDEX UX_Users_Email_Active ON dbo.Users(Email) WHERE IsDeleted=0;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Restaurants') AND name=N'UX_Restaurants_RestaurantCode_Active')
BEGIN
    CREATE UNIQUE INDEX UX_Restaurants_RestaurantCode_Active ON dbo.Restaurants(RestaurantCode) WHERE RestaurantCode IS NOT NULL AND IsDeleted=0;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Users') AND name=N'UX_Users_Mobile_Active')
BEGIN
    CREATE UNIQUE INDEX UX_Users_Mobile_Active ON dbo.Users(MobileNumber) WHERE MobileNumber IS NOT NULL AND IsDeleted=0;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.UserRestaurants') AND name=N'IX_UserRestaurants_UserId')
BEGIN
    CREATE INDEX IX_UserRestaurants_UserId ON dbo.UserRestaurants(UserId, IsDeleted) INCLUDE(RestaurantId, RoleId, IsDefaultRestaurant);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.UserRestaurants') AND name=N'IX_UserRestaurants_RestaurantId')
BEGIN
    CREATE INDEX IX_UserRestaurants_RestaurantId ON dbo.UserRestaurants(RestaurantId, IsDeleted) INCLUDE(UserId, RoleId);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Subscriptions') AND name=N'IX_Subscriptions_Restaurant_Status')
BEGIN
    CREATE INDEX IX_Subscriptions_Restaurant_Status ON dbo.Subscriptions(RestaurantId, Status, EndDate);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Categories') AND name=N'IX_Categories_Restaurant')
BEGIN
    CREATE INDEX IX_Categories_Restaurant ON dbo.Categories(RestaurantId, IsDeleted, CategoryName);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Products') AND name=N'IX_Products_Restaurant_Category')
BEGIN
    CREATE INDEX IX_Products_Restaurant_Category ON dbo.Products(RestaurantId, CategoryId, IsDeleted) INCLUDE(ProductName, Price, IsAvailable);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Floors') AND name=N'IX_Floors_Restaurant')
BEGIN
    CREATE INDEX IX_Floors_Restaurant ON dbo.Floors(RestaurantId, IsDeleted, SortOrder);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RestaurantTables') AND name=N'IX_RestaurantTables_Restaurant_Floor')
BEGIN
    CREATE INDEX IX_RestaurantTables_Restaurant_Floor ON dbo.RestaurantTables(RestaurantId, FloorId, IsDeleted);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Orders') AND name=N'IX_Orders_Restaurant_Date')
BEGIN
    CREATE INDEX IX_Orders_Restaurant_Date ON dbo.Orders(RestaurantId, CreatedDate DESC, IsDeleted) INCLUDE(OrderNumber, OrderStatus, TotalAmount, PaymentStatus);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.OrderItems') AND name=N'IX_OrderItems_OrderId')
BEGIN
    CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId, IsDeleted) INCLUDE(ProductId, Quantity, LineTotal);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Bills') AND name=N'IX_Bills_Restaurant_Date')
BEGIN
    CREATE INDEX IX_Bills_Restaurant_Date ON dbo.Bills(RestaurantId, CreatedDate DESC, IsDeleted) INCLUDE(InvoiceNumber, TotalAmount, BillStatus);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Payments') AND name=N'IX_Payments_Restaurant_Date')
BEGIN
    CREATE INDEX IX_Payments_Restaurant_Date ON dbo.Payments(RestaurantId, PaidDate DESC, IsDeleted) INCLUDE(Amount, PaymentMethod, PaymentStatus);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.KitchenTickets') AND name=N'IX_KitchenTickets_Restaurant_Status')
BEGIN
    CREATE INDEX IX_KitchenTickets_Restaurant_Status ON dbo.KitchenTickets(RestaurantId, TicketStatus, CreatedDate);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Reservations') AND name=N'IX_Reservations_Restaurant_Date')
BEGIN
    CREATE INDEX IX_Reservations_Restaurant_Date ON dbo.Reservations(RestaurantId, ReservationDate, ReservationTime, IsDeleted);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.InventoryItems') AND name=N'IX_InventoryItems_Restaurant_Name')
BEGIN
    CREATE INDEX IX_InventoryItems_Restaurant_Name ON dbo.InventoryItems(RestaurantId, IsDeleted, ItemName) INCLUDE(CurrentStock, ReorderLevel, CostPrice);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.StockMovements') AND name=N'IX_StockMovements_Restaurant_Item_Date')
BEGIN
    CREATE INDEX IX_StockMovements_Restaurant_Item_Date ON dbo.StockMovements(RestaurantId, InventoryItemId, MovementDate DESC, IsDeleted);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Suppliers') AND name=N'IX_Suppliers_Restaurant_Name')
BEGIN
    CREATE INDEX IX_Suppliers_Restaurant_Name ON dbo.Suppliers(RestaurantId, IsDeleted, SupplierName);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.PurchaseOrders') AND name=N'IX_PurchaseOrders_Restaurant_Date')
BEGIN
    CREATE INDEX IX_PurchaseOrders_Restaurant_Date ON dbo.PurchaseOrders(RestaurantId, PurchaseDate DESC, IsDeleted);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.SupportTickets') AND name=N'IX_SupportTickets_Restaurant_Status')
BEGIN
    CREATE INDEX IX_SupportTickets_Restaurant_Status ON dbo.SupportTickets(RestaurantId, TicketStatus, CreatedDate DESC, IsDeleted);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RefreshTokens') AND name=N'IX_RefreshTokens_User_Expiry')
BEGIN
    CREATE INDEX IX_RefreshTokens_User_Expiry ON dbo.RefreshTokens(UserId, ExpiresDate);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AuditLogs') AND name=N'IX_AuditLogs_Restaurant_Date')
BEGIN
    CREATE INDEX IX_AuditLogs_Restaurant_Date ON dbo.AuditLogs(RestaurantId, CreatedDate DESC);
END;
GO

/* ============================================================================
   11. INITIAL REFERENCE DATA
   Users are not seeded here. First Owner/Admin bootstrap will be handled by
   the authentication stored-procedure phase.
============================================================================ */


/* Idempotent system reference data. Existing custom rows are not overwritten. */
UPDATE dbo.Roles
SET IsSystemRole=1
WHERE RestaurantId IS NULL AND IsDeleted=0
  AND RoleName IN (N'Owner',N'Manager',N'Staff',N'Kitchen',N'Cashier');

INSERT dbo.Roles(RoleName,Description,IsSystemRole,RestaurantId)
SELECT v.RoleName,v.Description,1,NULL
FROM (VALUES
 (N'Owner',N'Restaurant owner'),
 (N'Manager',N'Restaurant manager'),
 (N'Staff',N'Restaurant staff member'),
 (N'Kitchen',N'Kitchen team member'),
 (N'Cashier',N'Cashier and POS operator')
) v(RoleName,Description)
WHERE NOT EXISTS(SELECT 1 FROM dbo.Roles r WHERE r.RoleName=v.RoleName AND r.RestaurantId IS NULL AND r.IsDeleted=0);

INSERT dbo.SubscriptionPlans(PlanCode,PlanName,Description,MonthlyPrice,QuarterlyPrice,YearlyPrice,TrialDays,FeaturesJson,IsActive,SortOrder)
SELECT v.PlanCode,v.PlanName,v.Description,0,0,0,v.TrialDays,v.FeaturesJson,1,v.SortOrder
FROM (VALUES
 (N'FREE',N'Free Trial',N'Initial trial plan',7,N'{"users":2,"restaurants":1}',1),
 (N'BASIC',N'Basic',N'Basic restaurant plan',0,N'{"users":5}',2),
 (N'PRO',N'Professional',N'Professional restaurant plan',0,N'{"users":20}',3)
) v(PlanCode,PlanName,Description,TrialDays,FeaturesJson,SortOrder)
WHERE NOT EXISTS(SELECT 1 FROM dbo.SubscriptionPlans p WHERE p.PlanCode=v.PlanCode);
GO


/* ============================================================================
   12. POST-INSTALL VALIDATION
============================================================================ */

SELECT DB_NAME() AS DatabaseName;
SELECT s.name AS SchemaName, t.name AS TableName
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id=t.schema_id
ORDER BY s.name, t.name;

SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name AS DataType,
    c.is_nullable AS IsNullable,
    c.is_identity AS IsIdentity
FROM sys.tables t
JOIN sys.columns c ON c.object_id=t.object_id
JOIN sys.types ty ON ty.user_type_id=c.user_type_id
WHERE c.is_identity=1
ORDER BY t.name;

SELECT
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fk.parent_object_id) AS TableName,
    COL_NAME(fkc.parent_object_id,fkc.parent_column_id) AS ColumnName,
    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
    COL_NAME(fkc.referenced_object_id,fkc.referenced_column_id) AS ReferencedColumn
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id
ORDER BY TableName, ForeignKeyName;

PRINT 'Base INT table structure is present. Continuing with the validated API alignment.';
GO


/* ============================================================================
   14. SUBSCRIPTION CATALOG + HISTORY INDEX
============================================================================ */
/*
    swapDigit subscription plans - additive, schema-aligned setup
    Database: swapDigitDb
    This module is included in DatabaseScript02; execute the consolidated script once.

    Safe to re-run:
      - Does not drop/recreate tables.
      - Does not delete subscriptions or audit history.
      - Updates plan catalogue values by PlanCode and inserts only missing plans.
*/
USE [swapDigitDb];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.SubscriptionPlans', N'U') IS NULL
    THROW 51000, 'dbo.SubscriptionPlans is missing. Run the main database table setup first.', 1;
IF OBJECT_ID(N'dbo.Subscriptions', N'U') IS NULL
    THROW 51001, 'dbo.Subscriptions is missing. Run the main database table setup first.', 1;
IF OBJECT_ID(N'dbo.SubscriptionAudit', N'U') IS NULL
    THROW 51002, 'dbo.SubscriptionAudit is missing. Run the main database table setup first.', 1;
GO

/* Fail clearly if this is an older incompatible subscription schema. */
IF COL_LENGTH(N'dbo.SubscriptionPlans', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'PlanName') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'Description') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'TrialDays') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'FeaturesJson') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'IsActive') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'SortOrder') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'UpdatedDate') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'IsDeleted') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'StartsDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'EndDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'CreatedDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'UpdatedBy') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'UpdatedDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'IsDeleted') IS NULL
    THROW 51003, 'Subscription schema is not the current INT-based swapDigit schema. Do not run a destructive reset; review the installed schema before proceeding.', 1;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Free Trial',
           Description = N'7-day free trial automatically assigned when an owner registers.',
           MonthlyPrice = 0, QuarterlyPrice = 0, YearlyPrice = 0,
           TrialDays = 7,
           FeaturesJson = N'["POS Billing","Orders","Tables","Menu Management","Basic Reports","Trial Access"]',
           IsActive = 1, SortOrder = 0, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'FREE';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'FREE', N'Free Trial', N'7-day free trial automatically assigned when an owner registers.',
             0, 0, 0, 7,
             N'["POS Billing","Orders","Tables","Menu Management","Basic Reports","Trial Access"]',
             1, 0, SYSUTCDATETIME(), 0);

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Basic',
           Description = N'Essential tools for a small restaurant.',
           MonthlyPrice = 499, QuarterlyPrice = 1299, YearlyPrice = 4999,
           TrialDays = 0,
           FeaturesJson = N'["POS Billing","Orders","Tables","Menu Management","Basic Reports"]',
           IsActive = 1, SortOrder = 1, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'BASIC';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'BASIC', N'Basic', N'Essential tools for a small restaurant.',
             499, 1299, 4999, 0,
             N'["POS Billing","Orders","Tables","Menu Management","Basic Reports"]',
             1, 1, SYSUTCDATETIME(), 0);

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Professional',
           Description = N'Advanced restaurant operations with inventory and kitchen workflows.',
           MonthlyPrice = 999, QuarterlyPrice = 2699, YearlyPrice = 9999,
           TrialDays = 0,
           FeaturesJson = N'["Everything in Basic","Inventory & Stock","Reservations","KOT","Advanced Reports"]',
           IsActive = 1, SortOrder = 2, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'PRO';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'PRO', N'Professional', N'Advanced restaurant operations with inventory and kitchen workflows.',
             999, 2699, 9999, 0,
             N'["Everything in Basic","Inventory & Stock","Reservations","KOT","Advanced Reports"]',
             1, 2, SYSUTCDATETIME(), 0);

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Business',
           Description = N'Complete restaurant operations for growing teams.',
           MonthlyPrice = 1999, QuarterlyPrice = 5399, YearlyPrice = 19999,
           TrialDays = 0,
           FeaturesJson = N'["Everything in Professional","Staff Management","Priority Support","Multi-user Access"]',
           IsActive = 1, SortOrder = 3, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'BUSINESS';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'BUSINESS', N'Business', N'Complete restaurant operations for growing teams.',
             1999, 5399, 19999, 0,
             N'["Everything in Professional","Staff Management","Priority Support","Multi-user Access"]',
             1, 3, SYSUTCDATETIME(), 0);

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Subscriptions')
          AND name = N'IX_Subscriptions_Restaurant_CreatedDate'
    )
        CREATE INDEX IX_Subscriptions_Restaurant_CreatedDate
            ON dbo.Subscriptions(RestaurantId, CreatedDate DESC)
            INCLUDE(SubscriptionPlanId, Status, EndDate, BillingCycle, Amount)
            WHERE IsDeleted = 0;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.SubscriptionAudit')
          AND name = N'IX_SubscriptionAudit_Restaurant_ActionDate'
    )
        CREATE INDEX IX_SubscriptionAudit_Restaurant_ActionDate
            ON dbo.SubscriptionAudit(RestaurantId, ActionDate DESC)
            INCLUDE(SubscriptionId, ActionType)
            WHERE IsDeleted = 0;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

SELECT SubscriptionPlanId, PlanCode, PlanName, MonthlyPrice, QuarterlyPrice,
       YearlyPrice, TrialDays, IsActive
FROM dbo.SubscriptionPlans
WHERE IsDeleted = 0
ORDER BY SortOrder, PlanName;
GO

PRINT 'Subscription plans are aligned with the INT-based schema. Existing subscriptions and audit records were preserved.';
GO

/*
    swapDigit subscription details/history support
    Database: swapDigitDb
    Run after 02_Subscription_Activation.sql.

    This is an additive, re-runnable script:
      - Does not drop or recreate tables.
      - Does not delete or update subscription records.
      - Validates the columns used by the subscription history API.
      - Adds a filtered read index only when it is missing.
*/
USE [swapDigitDb];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.Subscriptions', N'U') IS NULL
    THROW 51200, 'dbo.Subscriptions is missing. Run the existing database setup first.', 1;

IF OBJECT_ID(N'dbo.SubscriptionPlans', N'U') IS NULL
    THROW 51201, 'dbo.SubscriptionPlans is missing. Run 02_Subscription_Activation.sql first.', 1;
GO

IF COL_LENGTH(N'dbo.Subscriptions', N'SubscriptionId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'RestaurantId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'BillingCycle') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'Amount') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'StartsDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'EndDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'Status') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'CreatedDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'IsDeleted') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'PlanCode') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'PlanName') IS NULL
    THROW 51202, 'The installed subscription schema does not match the API history query. No data was changed.', 1;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Subscriptions')
      AND name = N'IX_Subscriptions_Restaurant_History'
)
BEGIN
    CREATE INDEX IX_Subscriptions_Restaurant_History
        ON dbo.Subscriptions(RestaurantId, CreatedDate DESC, SubscriptionId DESC)
        INCLUDE(SubscriptionPlanId, BillingCycle, Amount, StartsDate, EndDate, Status)
        WHERE IsDeleted = 0;
END;
GO

/* Verification: this should return the latest subscription rows for each restaurant. */
SELECT TOP (50)
    s.SubscriptionId,
    s.RestaurantId,
    sp.PlanCode,
    sp.PlanName,
    s.BillingCycle,
    s.Amount,
    s.StartsDate,
    s.EndDate,
    s.Status,
    s.CreatedDate
FROM dbo.Subscriptions AS s
INNER JOIN dbo.SubscriptionPlans AS sp
    ON sp.SubscriptionPlanId = s.SubscriptionPlanId
WHERE s.IsDeleted = 0
ORDER BY s.RestaurantId, s.CreatedDate DESC, s.SubscriptionId DESC;
GO

SELECT
    N'IX_Subscriptions_Restaurant_History' AS IndexName,
    CASE WHEN EXISTS
    (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Subscriptions')
          AND name = N'IX_Subscriptions_Restaurant_History'
    ) THEN N'ENABLED' ELSE N'MISSING' END AS IndexStatus;
GO


/* ============================================================================
   15. API STORED PROCEDURES - core dashboard, reservation, reports, auth
============================================================================ */
CREATE OR ALTER PROCEDURE dbo.usp_Auth_RegisterOwner
    @FullName       NVARCHAR(150),
    @Email          NVARCHAR(256),
    @MobileNumber   NVARCHAR(25),
    @PasswordHash   NVARCHAR(500),
    @RestaurantName NVARCHAR(180)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @FullName = LTRIM(RTRIM(@FullName));
    SET @Email = LOWER(LTRIM(RTRIM(@Email)));
    SET @MobileNumber = LTRIM(RTRIM(@MobileNumber));
    SET @RestaurantName = LTRIM(RTRIM(@RestaurantName));

    IF NULLIF(@FullName, N'') IS NULL
       OR NULLIF(@Email, N'') IS NULL
       OR NULLIF(@MobileNumber, N'') IS NULL
       OR NULLIF(@PasswordHash, N'') IS NULL
       OR NULLIF(@RestaurantName, N'') IS NULL
    BEGIN
        SELECT CAST(0 AS BIT) AS Success, N'All registration fields are required.' AS Message;
        RETURN;
    END;

    DECLARE
        @UserId INT,
        @RestaurantId INT,
        @SubscriptionId INT,
        @OwnerRoleId INT,
        @FreePlanId INT,
        @TrialDays INT,
        @Now DATETIME2(0) = SYSUTCDATETIME();

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
            WHERE Email = @Email AND IsDeleted = 0
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success,
                   N'This email address is already registered.' AS Message;
            RETURN;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
            WHERE MobileNumber = @MobileNumber AND IsDeleted = 0
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success,
                   N'This mobile number is already registered.' AS Message;
            RETURN;
        END;

        -- Restaurant names are unique across all active (non-deleted) restaurants.
        -- Registration is infrequent, so take a short table lock to prevent two
        -- concurrent registrations from passing this check at the same time.
        IF EXISTS
        (
            SELECT 1
            FROM dbo.Restaurants WITH (TABLOCKX, HOLDLOCK)
            WHERE IsDeleted = 0
              AND LOWER(LTRIM(RTRIM(RestaurantName))) = LOWER(@RestaurantName)
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success,
                   N'This restaurant name is already registered. Please use a different name.' AS Message;
            RETURN;
        END;

        SELECT @OwnerRoleId = RoleId
        FROM dbo.Roles
        WHERE RoleName = N'Owner' AND IsDeleted = 0;

        SELECT
            @FreePlanId = SubscriptionPlanId,
            @TrialDays = TrialDays
        FROM dbo.SubscriptionPlans
        WHERE PlanCode = N'FREE' AND IsActive = 1 AND IsDeleted = 0;

        IF @OwnerRoleId IS NULL OR @FreePlanId IS NULL OR @TrialDays IS NULL
            THROW 51001, 'Required Owner role or active FREE subscription plan is missing.', 1;

        INSERT dbo.Users
        (
            FullName, Email, MobileNumber, PasswordHash,
            IsEmailVerified, IsActive, CreatedDate, IsDeleted
        )
        VALUES
        (
            @FullName, @Email, @MobileNumber, @PasswordHash,
            0, 1, @Now, 0
        );

        SET @UserId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT dbo.Restaurants
        (
            RestaurantName, IsActive, CreatedBy, CreatedDate, IsDeleted
        )
        VALUES
        (
            @RestaurantName, 1, @UserId, @Now, 0
        );

        SET @RestaurantId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT dbo.UserRestaurants
        (
            UserId, RestaurantId, RoleId, IsDefaultRestaurant,
            JoinedDate, CreatedBy, CreatedDate, IsDeleted
        )
        VALUES
        (
            @UserId, @RestaurantId, @OwnerRoleId, 1,
            @Now, @UserId, @Now, 0
        );

        INSERT dbo.Subscriptions
        (
            RestaurantId, SubscriptionPlanId, StartsDate, EndDate,
            Status, BillingCycle, Amount, AutoRenew,
            CreatedBy, CreatedDate, IsDeleted
        )
        VALUES
        (
            @RestaurantId, @FreePlanId, @Now, DATEADD(DAY, @TrialDays, @Now),
            N'Trial', N'Trial', 0, 0,
            @UserId, @Now, 0
        );

        SET @SubscriptionId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT dbo.SubscriptionAudit
        (
            SubscriptionId, RestaurantId, ActionType,
            OldValuesJson, NewValuesJson, ActionDate,
            CreatedBy, CreatedDate, IsDeleted
        )
        VALUES
        (
            @SubscriptionId, @RestaurantId, N'Created',
            NULL,
            (
                SELECT
                    @SubscriptionId AS subscriptionId,
                    @RestaurantId AS restaurantId,
                    @FreePlanId AS subscriptionPlanId,
                    N'FREE' AS planCode,
                    @TrialDays AS trialDays,
                    @Now AS startsDate,
                    DATEADD(DAY, @TrialDays, @Now) AS endDate,
                    N'Trial' AS status
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
            ),
            @Now, @UserId, @Now, 0
        );

        COMMIT TRANSACTION;

        SELECT
            CAST(1 AS BIT) AS Success,
            N'Owner registration completed.' AS Message,
            @UserId AS UserId,
            @RestaurantId AS RestaurantId,
            @SubscriptionId AS SubscriptionId,
            @TrialDays AS TrialDays;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_LoginUser
    @Identifier NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;

    SET @Identifier = LTRIM(RTRIM(@Identifier));

    SELECT TOP (1)
        U.UserId,
        U.FullName,
        U.Email,
        U.MobileNumber,
        U.PasswordHash,
        U.IsActive,
        UR.RoleId,
        R.RoleName AS Role,
        UR.RestaurantId,
        RS.RestaurantName,
        S.SubscriptionId,
        S.Status AS SubscriptionStatus,
        S.EndDate AS SubscriptionEndDate
    FROM dbo.Users U
    OUTER APPLY
    (
        SELECT TOP (1) UserRestaurantId, UserId, RestaurantId, RoleId, IsDefaultRestaurant
        FROM dbo.UserRestaurants
        WHERE UserId = U.UserId AND IsDeleted = 0
        ORDER BY IsDefaultRestaurant DESC, UserRestaurantId
    ) UR
    LEFT JOIN dbo.Roles R
        ON R.RoleId = UR.RoleId AND R.IsDeleted = 0
    LEFT JOIN dbo.Restaurants RS
        ON RS.RestaurantId = UR.RestaurantId AND RS.IsDeleted = 0
    OUTER APPLY
    (
        SELECT TOP (1) SubscriptionId, Status, EndDate
        FROM dbo.Subscriptions
        WHERE RestaurantId = UR.RestaurantId
          AND IsDeleted = 0
        ORDER BY CreatedDate DESC, SubscriptionId DESC
    ) S
    WHERE (U.Email = LOWER(@Identifier) OR U.MobileNumber = @Identifier)
      AND U.IsDeleted = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_GetUserRestaurants
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        UR.UserRestaurantId,
        RS.RestaurantId,
        RS.RestaurantName,
        UR.RoleId,
        R.RoleName AS Role,
        UR.IsDefaultRestaurant,
        S.SubscriptionId,
        S.Status AS SubscriptionStatus,
        S.EndDate AS SubscriptionEndDate,
        SP.PlanCode,
        SP.PlanName
    FROM dbo.UserRestaurants UR
    INNER JOIN dbo.Restaurants RS
        ON RS.RestaurantId = UR.RestaurantId
    INNER JOIN dbo.Roles R
        ON R.RoleId = UR.RoleId
    OUTER APPLY
    (
        SELECT TOP (1) SubscriptionId, SubscriptionPlanId, Status, EndDate
        FROM dbo.Subscriptions
        WHERE RestaurantId = RS.RestaurantId
          AND IsDeleted = 0
        ORDER BY CreatedDate DESC, SubscriptionId DESC
    ) S
    LEFT JOIN dbo.SubscriptionPlans SP
        ON SP.SubscriptionPlanId = S.SubscriptionPlanId
    WHERE UR.UserId = @UserId
      AND UR.IsDeleted = 0
      AND RS.IsDeleted = 0
    ORDER BY UR.IsDefaultRestaurant DESC, RS.RestaurantName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_CreateRefreshToken
    @UserId INT,
    @TokenHash CHAR(64),
    @ExpiresAt DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId=@UserId AND IsActive=1 AND IsDeleted=0)
        THROW 51010, 'Active user was not found.', 1;

    INSERT dbo.RefreshTokens(UserId,TokenHash,ExpiresDate,CreatedBy,CreatedDate,IsDeleted)
    VALUES(@UserId,@TokenHash,@ExpiresAt,@UserId,SYSUTCDATETIME(),0);

    SELECT CONVERT(INT,SCOPE_IDENTITY()) AS RefreshTokenId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_GetPasswordRecord
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId,PasswordHash
    FROM dbo.Users
    WHERE UserId=@UserId AND IsActive=1 AND IsDeleted=0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_ChangePassword
    @UserId INT,
    @Email NVARCHAR(256),
    @PasswordHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @RowsAffected INT = 0;

    SET @Email = LOWER(LTRIM(RTRIM(@Email)));

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.Users
        SET PasswordHash=@PasswordHash,
            UpdatedBy=@UserId,
            UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId
          AND Email=@Email
          AND IsActive=1
          AND IsDeleted=0;

        SET @RowsAffected = @@ROWCOUNT;

        IF @RowsAffected = 1
        BEGIN
            UPDATE dbo.RefreshTokens
            SET RevokedDate=SYSUTCDATETIME(),
                UpdatedBy=@UserId,
                UpdatedDate=SYSUTCDATETIME()
            WHERE UserId=@UserId AND RevokedDate IS NULL AND IsDeleted=0;
        END;

        COMMIT TRANSACTION;
        SELECT @RowsAffected AS RowsAffected;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_GetUserIdByEmail
    @Email NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId,Email
    FROM dbo.Users
    WHERE Email=LOWER(LTRIM(RTRIM(@Email)))
      AND IsActive=1 AND IsDeleted=0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_StartPasswordReset
    @Email NVARCHAR(256),
    @CodeHash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @UserId INT;

    SELECT @UserId=UserId
    FROM dbo.Users
    WHERE Email=LOWER(LTRIM(RTRIM(@Email)))
      AND IsActive=1 AND IsDeleted=0;

    IF @UserId IS NULL
    BEGIN
        SELECT CAST(0 AS BIT) AS Found,CAST(0 AS BIT) AS CanSend;
        RETURN;
    END;

    UPDATE dbo.PasswordResetCodes
    SET UsedDate=SYSUTCDATETIME(),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND UsedDate IS NULL AND IsDeleted=0;

    INSERT dbo.PasswordResetCodes(UserId,CodeHash,ExpiresDate,CreatedBy,CreatedDate,IsDeleted)
    VALUES(@UserId,@CodeHash,DATEADD(MINUTE,10,SYSUTCDATETIME()),@UserId,SYSUTCDATETIME(),0);

    SELECT CAST(1 AS BIT) AS Found,CAST(1 AS BIT) AS CanSend;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_ResetPassword
    @Email NVARCHAR(256),
    @CodeHash CHAR(64),
    @PasswordHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @UserId INT,@ResetId INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @UserId=UserId
        FROM dbo.Users WITH (UPDLOCK,HOLDLOCK)
        WHERE Email=LOWER(LTRIM(RTRIM(@Email)))
          AND IsActive=1 AND IsDeleted=0;

        IF @UserId IS NOT NULL
        BEGIN
            SELECT TOP (1) @ResetId=PasswordResetCodeId
            FROM dbo.PasswordResetCodes WITH (UPDLOCK,ROWLOCK)
            WHERE UserId=@UserId AND CodeHash=@CodeHash
              AND UsedDate IS NULL AND ExpiresDate>SYSUTCDATETIME() AND IsDeleted=0
            ORDER BY CreatedDate DESC,PasswordResetCodeId DESC;
        END;

        IF @ResetId IS NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success;
            RETURN;
        END;

        UPDATE dbo.Users
        SET PasswordHash=@PasswordHash,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId;

        UPDATE dbo.PasswordResetCodes
        SET UsedDate=SYSUTCDATETIME(),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId AND UsedDate IS NULL AND IsDeleted=0;

        UPDATE dbo.RefreshTokens
        SET RevokedDate=SYSUTCDATETIME(),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId AND RevokedDate IS NULL AND IsDeleted=0;

        COMMIT TRANSACTION;
        SELECT CAST(1 AS BIT) AS Success;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_RotateRefreshToken
    @OldTokenHash CHAR(64),
    @NewTokenHash CHAR(64),
    @ExpiresAt DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @UserId INT,@RefreshTokenId INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT TOP (1) @RefreshTokenId=RefreshTokenId,@UserId=UserId
        FROM dbo.RefreshTokens WITH (UPDLOCK,ROWLOCK)
        WHERE TokenHash=@OldTokenHash AND RevokedDate IS NULL
          AND ExpiresDate>SYSUTCDATETIME() AND IsDeleted=0
        ORDER BY RefreshTokenId DESC;

        IF @RefreshTokenId IS NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success;
            RETURN;
        END;

        UPDATE dbo.RefreshTokens
        SET RevokedDate=SYSUTCDATETIME(),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
        WHERE RefreshTokenId=@RefreshTokenId;

        INSERT dbo.RefreshTokens(UserId,TokenHash,ExpiresDate,CreatedBy,CreatedDate,IsDeleted)
        VALUES(@UserId,@NewTokenHash,@ExpiresAt,@UserId,SYSUTCDATETIME(),0);

        COMMIT TRANSACTION;

        SELECT CAST(1 AS BIT) AS Success,
               U.UserId,U.FullName,U.Email,
               COALESCE(R.RoleName,N'Owner') AS Role,
               UR.RestaurantId,RS.RestaurantName
        FROM dbo.Users U
        OUTER APPLY
        (
            SELECT TOP (1) RestaurantId,RoleId
            FROM dbo.UserRestaurants
            WHERE UserId=U.UserId AND IsDeleted=0
            ORDER BY IsDefaultRestaurant DESC,UserRestaurantId
        ) UR
        LEFT JOIN dbo.Restaurants RS ON RS.RestaurantId=UR.RestaurantId AND RS.IsDeleted=0
        LEFT JOIN dbo.Roles R ON R.RoleId=UR.RoleId AND R.IsDeleted=0
        WHERE U.UserId=@UserId AND U.IsActive=1 AND U.IsDeleted=0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_GetMe
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT U.UserId,U.FullName,U.Email,U.MobileNumber,
           U.IsEmailVerified,U.IsActive,
           RS.RestaurantId,RS.RestaurantName,R.RoleName AS Role,
           UR.IsDefaultRestaurant,
           S.Status AS SubscriptionStatus,S.EndDate AS SubscriptionEndDate
    FROM dbo.Users U
    OUTER APPLY
    (
        SELECT TOP (1) RestaurantId,RoleId,IsDefaultRestaurant
        FROM dbo.UserRestaurants
        WHERE UserId=U.UserId AND IsDeleted=0
        ORDER BY IsDefaultRestaurant DESC,UserRestaurantId
    ) UR
    LEFT JOIN dbo.Restaurants RS ON RS.RestaurantId=UR.RestaurantId AND RS.IsDeleted=0
    LEFT JOIN dbo.Roles R ON R.RoleId=UR.RoleId AND R.IsDeleted=0
    OUTER APPLY
    (
        SELECT TOP (1) Status,EndDate
        FROM dbo.Subscriptions
        WHERE RestaurantId=UR.RestaurantId AND IsDeleted=0
        ORDER BY CreatedDate DESC,SubscriptionId DESC
    ) S
    WHERE U.UserId=@UserId AND U.IsDeleted=0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auth_Logout
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RefreshTokens
    SET RevokedDate=SYSUTCDATETIME(),
        UpdatedBy=@UserId,
        UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND RevokedDate IS NULL AND IsDeleted=0;

    SELECT @@ROWCOUNT AS RowsAffected;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_Summary
    @RestaurantId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TodayUtc DATETIME2(0) = CONVERT(DATE, SYSUTCDATETIME());
    DECLARE @TomorrowUtc DATETIME2(0) = DATEADD(DAY, 1, @TodayUtc);
    DECLARE @TodayDate DATE = CONVERT(DATE, @TodayUtc);

    SELECT
        (SELECT COUNT(1) FROM dbo.Orders
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0
           AND CreatedDate >= @TodayUtc AND CreatedDate < @TomorrowUtc) AS TodayOrders,
        (SELECT COALESCE(SUM(AmountPaid),0) FROM dbo.Bills
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0
           AND CreatedDate >= @TodayUtc AND CreatedDate < @TomorrowUtc) AS TodaySales,
        (SELECT COUNT(1) FROM dbo.Reservations
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0
           AND ReservationDate=@TodayDate) AS TodayReservations,
        (SELECT COUNT(1) FROM dbo.RestaurantTables
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0
           AND TableStatus=N'Available') AS AvailableTables,
        (SELECT COUNT(1) FROM dbo.Orders
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0
           AND OrderStatus NOT IN(N'Completed',N'Cancelled')) AS ActiveOrders,
        (SELECT COUNT(1) FROM dbo.RestaurantTables
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0) AS TotalTables,
        (SELECT COUNT(1) FROM dbo.RestaurantTables
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0
           AND TableStatus<>N'Available') AS OccupiedTables,
        (SELECT COALESCE(SUM(GuestCount),0) FROM dbo.Reservations
         WHERE RestaurantId=@RestaurantId AND IsDeleted=0
           AND ReservationDate>=@TodayDate
           AND ReservationStatus IN(N'Pending',N'Confirmed')) AS UpcomingGuests;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_Sales
    @RestaurantId INT,
    @FromUtc DATETIME2(0),
    @ToUtcExclusive DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        CONVERT(DATE, B.CreatedDate) AS SaleDate,
        COUNT(1) AS BillCount,
        SUM(B.AmountPaid) AS GrossSales,
        SUM(B.DiscountAmount) AS Discounts,
        SUM(B.TaxAmount) AS Tax
    FROM dbo.Bills B
    WHERE B.RestaurantId = @RestaurantId
      AND B.IsDeleted = 0
      AND B.AmountPaid > 0
      AND B.CreatedDate >= @FromUtc
      AND B.CreatedDate < @ToUtcExclusive
    GROUP BY CONVERT(DATE, B.CreatedDate)
    ORDER BY SaleDate;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_TopProducts
    @RestaurantId INT,
    @FromUtc DATETIME2(0),
    @ToUtcExclusive DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (10)
        OI.ProductName AS Name,
        CONVERT(INT, SUM(OI.Quantity)) AS QuantitySold,
        SUM(OI.LineTotal) AS Sales
    FROM dbo.OrderItems OI
    INNER JOIN dbo.Orders O
        ON O.OrderId = OI.OrderId
       AND O.RestaurantId = OI.RestaurantId
       AND O.IsDeleted = 0
    WHERE OI.RestaurantId = @RestaurantId
      AND OI.IsDeleted = 0
      AND O.CreatedDate >= @FromUtc
      AND O.CreatedDate < @ToUtcExclusive
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Bills B
          WHERE B.OrderId = O.OrderId
            AND B.RestaurantId = @RestaurantId
            AND B.IsDeleted = 0
            AND B.AmountPaid >= B.TotalAmount
      )
    GROUP BY OI.ProductName
    ORDER BY SUM(OI.Quantity) DESC, SUM(OI.LineTotal) DESC, OI.ProductName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reservations_GetById
    @ReservationId INT,
    @RestaurantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.ReservationId, r.GuestName, r.MobileNumber, r.GuestEmail,
           r.ReservationDate, r.ReservationTime, r.GuestCount,
           r.RestaurantTableId AS TableId, t.TableName,
           r.ReservationStatus AS Status, r.SpecialRequest AS Notes,
           r.CreatedDate AS CreatedAt
    FROM dbo.Reservations r
    LEFT JOIN dbo.RestaurantTables t
      ON t.RestaurantTableId = r.RestaurantTableId
     AND t.RestaurantId = r.RestaurantId
     AND t.IsDeleted = 0
    WHERE r.ReservationId = @ReservationId
      AND r.RestaurantId = @RestaurantId
      AND r.IsDeleted = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reservations_List
    @RestaurantId INT,
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @ReservationDate DATE = NULL,
    @Status NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 25
                         WHEN @PageSize > 101 THEN 101 ELSE @PageSize END;

    SELECT r.ReservationId, r.GuestName, r.MobileNumber, r.GuestEmail,
           r.ReservationDate, r.ReservationTime, r.GuestCount,
           r.RestaurantTableId AS TableId, t.TableName,
           r.ReservationStatus AS Status, r.SpecialRequest AS Notes,
           r.CreatedDate AS CreatedAt
    FROM dbo.Reservations r
    LEFT JOIN dbo.RestaurantTables t
      ON t.RestaurantTableId = r.RestaurantTableId
     AND t.RestaurantId = r.RestaurantId
     AND t.IsDeleted = 0
    WHERE r.RestaurantId = @RestaurantId
      AND r.IsDeleted = 0
      AND (@ReservationDate IS NULL OR r.ReservationDate = @ReservationDate)
      AND (@Status IS NULL OR r.ReservationStatus = @Status)
    ORDER BY r.ReservationDate DESC, r.ReservationTime DESC, r.ReservationId DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reservations_Create
    @RestaurantId INT,
    @RestaurantTableId INT = NULL,
    @GuestName NVARCHAR(150),
    @MobileNumber NVARCHAR(25),
    @ReservationDate DATE,
    @ReservationTime TIME(0),
    @GuestCount INT,
    @SpecialRequest NVARCHAR(1000) = NULL,
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@GuestName)), N'') IS NULL OR @GuestCount < 1
        THROW 51001, 'Guest name and a positive guest count are required.', 1;

    BEGIN TRANSACTION;

    IF @RestaurantTableId IS NOT NULL
    BEGIN
        DECLARE @Capacity INT;

        SELECT @Capacity = Capacity
        FROM dbo.RestaurantTables WITH (UPDLOCK, HOLDLOCK)
        WHERE RestaurantTableId = @RestaurantTableId
          AND RestaurantId = @RestaurantId
          AND IsDeleted = 0
          AND TableStatus <> N'OutOfService';

        IF @Capacity IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 51002, 'Selected table was not found in this restaurant or is unavailable.', 1;
        END;

        IF @GuestCount > @Capacity
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 51003, 'Guest count exceeds the selected table capacity.', 1;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.Reservations WITH (UPDLOCK, HOLDLOCK)
            WHERE RestaurantId = @RestaurantId
              AND RestaurantTableId = @RestaurantTableId
              AND ReservationDate = @ReservationDate
              AND ABS(DATEDIFF(MINUTE, CAST(ReservationTime AS DATETIME2),
                               CAST(@ReservationTime AS DATETIME2))) < 90
              AND IsDeleted = 0
              AND ReservationStatus IN (N'Pending', N'Confirmed')
        )
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 51004, 'This table already has a reservation around the selected time.', 1;
        END;
    END;

    INSERT dbo.Reservations
        (RestaurantId, RestaurantTableId, GuestName, MobileNumber,
         ReservationDate, ReservationTime, GuestCount, ReservationStatus,
         SpecialRequest, CreatedBy, CreatedDate, IsDeleted)
    VALUES
        (@RestaurantId, @RestaurantTableId, LTRIM(RTRIM(@GuestName)),
         LTRIM(RTRIM(@MobileNumber)), @ReservationDate, @ReservationTime,
         @GuestCount, N'Pending', @SpecialRequest, @UserId, SYSUTCDATETIME(), 0);

    DECLARE @NewReservationId INT = CONVERT(INT, SCOPE_IDENTITY());
    COMMIT TRANSACTION;

    SELECT @NewReservationId AS ReservationId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reservations_Update
    @ReservationId INT,
    @RestaurantId INT,
    @RestaurantTableId INT = NULL,
    @GuestName NVARCHAR(150),
    @MobileNumber NVARCHAR(25),
    @ReservationDate DATE,
    @ReservationTime TIME(0),
    @GuestCount INT,
    @SpecialRequest NVARCHAR(1000) = NULL,
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@GuestName)), N'') IS NULL OR @GuestCount < 1
        THROW 51001, 'Guest name and a positive guest count are required.', 1;

    BEGIN TRANSACTION;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Reservations WITH (UPDLOCK, HOLDLOCK)
        WHERE ReservationId = @ReservationId
          AND RestaurantId = @RestaurantId
          AND IsDeleted = 0
          AND ReservationStatus IN (N'Pending', N'Confirmed')
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 51005, 'Reservation was not found or cannot be edited in its current status.', 1;
    END;

    IF @RestaurantTableId IS NOT NULL
    BEGIN
        DECLARE @Capacity INT;

        SELECT @Capacity = Capacity
        FROM dbo.RestaurantTables WITH (UPDLOCK, HOLDLOCK)
        WHERE RestaurantTableId = @RestaurantTableId
          AND RestaurantId = @RestaurantId
          AND IsDeleted = 0
          AND TableStatus <> N'OutOfService';

        IF @Capacity IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 51002, 'Selected table was not found in this restaurant or is unavailable.', 1;
        END;

        IF @GuestCount > @Capacity
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 51003, 'Guest count exceeds the selected table capacity.', 1;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.Reservations WITH (UPDLOCK, HOLDLOCK)
            WHERE RestaurantId = @RestaurantId
              AND RestaurantTableId = @RestaurantTableId
              AND ReservationId <> @ReservationId
              AND ReservationDate = @ReservationDate
              AND ABS(DATEDIFF(MINUTE, CAST(ReservationTime AS DATETIME2),
                               CAST(@ReservationTime AS DATETIME2))) < 90
              AND IsDeleted = 0
              AND ReservationStatus IN (N'Pending', N'Confirmed')
        )
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 51004, 'This table already has a reservation around the selected time.', 1;
        END;
    END;

    UPDATE dbo.Reservations
    SET RestaurantTableId = @RestaurantTableId,
        GuestName = LTRIM(RTRIM(@GuestName)),
        MobileNumber = LTRIM(RTRIM(@MobileNumber)),
        ReservationDate = @ReservationDate,
        ReservationTime = @ReservationTime,
        GuestCount = @GuestCount,
        SpecialRequest = @SpecialRequest,
        UpdatedBy = @UserId,
        UpdatedDate = SYSUTCDATETIME()
    WHERE ReservationId = @ReservationId
      AND RestaurantId = @RestaurantId
      AND IsDeleted = 0;

    COMMIT TRANSACTION;
    SELECT CAST(1 AS BIT) AS Updated;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reservations_UpdateStatus
    @ReservationId INT,
    @RestaurantId INT,
    @Status NVARCHAR(30),
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @Status NOT IN (N'Pending', N'Confirmed', N'Cancelled',
                       N'Seated', N'Completed', N'NoShow')
        THROW 51006, 'Invalid reservation status.', 1;

    UPDATE dbo.Reservations
    SET ReservationStatus = @Status,
        UpdatedBy = @UserId,
        UpdatedDate = SYSUTCDATETIME()
    WHERE ReservationId = @ReservationId
      AND RestaurantId = @RestaurantId
      AND IsDeleted = 0;

    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reservations_Delete
    @ReservationId INT,
    @RestaurantId INT,
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Reservations
    SET IsDeleted = 1,
        DeletedBy = @UserId,
        DeletedDate = SYSUTCDATETIME()
    WHERE ReservationId = @ReservationId
      AND RestaurantId = @RestaurantId
      AND IsDeleted = 0;

    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reports_Summary
    @RestaurantId INT,
    @FromUtc DATETIME2(0),
    @ToUtcExclusive DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        COALESCE(SUM(CASE WHEN B.BillStatus=N'Paid' THEN B.AmountPaid ELSE 0 END),0) AS PaidRevenue,
        COALESCE(SUM(B.BalanceAmount),0) AS OutstandingAmount,
        COALESCE(SUM(B.DiscountAmount),0) AS Discounts,
        COALESCE(SUM(B.TaxAmount),0) AS TaxAmount,
        COUNT(B.BillId) AS TotalBills,
        COALESCE(SUM(CASE WHEN B.BillStatus=N'Paid' THEN 1 ELSE 0 END),0) AS PaidBills,
        COALESCE(SUM(CASE WHEN B.BillStatus=N'Unpaid' THEN 1 ELSE 0 END),0) AS UnpaidBills,
        (SELECT COUNT(1) FROM dbo.Orders O
         WHERE O.RestaurantId=@RestaurantId AND O.IsDeleted=0
           AND O.CreatedDate>=@FromUtc AND O.CreatedDate<@ToUtcExclusive) AS TotalOrders,
        (SELECT COUNT(1) FROM dbo.Orders O
         WHERE O.RestaurantId=@RestaurantId AND O.IsDeleted=0
           AND O.OrderStatus=N'Completed'
           AND O.CreatedDate>=@FromUtc AND O.CreatedDate<@ToUtcExclusive) AS CompletedOrders,
        (SELECT COUNT(1) FROM dbo.Orders O
         WHERE O.RestaurantId=@RestaurantId AND O.IsDeleted=0
           AND O.OrderStatus NOT IN(N'Completed',N'Cancelled')
           AND O.CreatedDate>=@FromUtc AND O.CreatedDate<@ToUtcExclusive) AS OpenOrders,
        (SELECT COUNT(1) FROM dbo.Orders O
         WHERE O.RestaurantId=@RestaurantId AND O.IsDeleted=0
           AND O.OrderStatus=N'Cancelled'
           AND O.CreatedDate>=@FromUtc AND O.CreatedDate<@ToUtcExclusive) AS CancelledOrders,
        (SELECT COUNT(1) FROM dbo.Reservations R
         WHERE R.RestaurantId=@RestaurantId AND R.IsDeleted=0
           AND R.ReservationStatus NOT IN(N'Completed',N'Cancelled',N'NoShow')
           AND R.ReservationDate>=CONVERT(DATE,@FromUtc)
           AND R.ReservationDate<CONVERT(DATE,@ToUtcExclusive)) AS Reservations
    FROM dbo.Bills B
    WHERE B.RestaurantId=@RestaurantId AND B.IsDeleted=0
      AND B.CreatedDate>=@FromUtc AND B.CreatedDate<@ToUtcExclusive;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reports_PaymentBreakdown
    @RestaurantId INT,
    @FromUtc DATETIME2(0),
    @ToUtcExclusive DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT PaymentMethod, COUNT(1) AS PaymentCount, SUM(Amount) AS TotalAmount
    FROM dbo.Payments
    WHERE RestaurantId=@RestaurantId AND IsDeleted=0
      AND PaymentStatus=N'Completed'
      AND PaidDate>=@FromUtc AND PaidDate<@ToUtcExclusive
    GROUP BY PaymentMethod
    ORDER BY SUM(Amount) DESC, PaymentMethod;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reports_OrderStatuses
    @RestaurantId INT,
    @FromUtc DATETIME2(0),
    @ToUtcExclusive DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT OrderStatus AS Status, COUNT(1) AS OrderCount,
           COALESCE(SUM(TotalAmount),0) AS OrderValue
    FROM dbo.Orders
    WHERE RestaurantId=@RestaurantId AND IsDeleted=0
      AND CreatedDate>=@FromUtc AND CreatedDate<@ToUtcExclusive
    GROUP BY OrderStatus
    ORDER BY COUNT(1) DESC, OrderStatus;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reports_StaffPerformance
    @RestaurantId INT,
    @FromUtc DATETIME2(0),
    @ToUtcExclusive DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT U.UserId, U.FullName AS StaffName,
           COUNT(O.OrderId) AS OrderCount,
           SUM(CASE WHEN O.OrderStatus=N'Completed' THEN 1 ELSE 0 END) AS CompletedOrders,
           COALESCE(SUM(CASE WHEN O.OrderStatus=N'Completed' THEN O.TotalAmount ELSE 0 END),0) AS CompletedSales
    FROM dbo.Orders O
    INNER JOIN dbo.Users U ON U.UserId=O.CreatedBy
    WHERE O.RestaurantId=@RestaurantId AND O.IsDeleted=0
      AND U.IsDeleted=0
      AND O.CreatedDate>=@FromUtc AND O.CreatedDate<@ToUtcExclusive
    GROUP BY U.UserId,U.FullName
    ORDER BY SUM(CASE WHEN O.OrderStatus=N'Completed' THEN O.TotalAmount ELSE 0 END) DESC,U.FullName;
END;
GO


/* ============================================================================
   RESTAURANT ACCOUNT / MULTI-RESTAURANT PROCEDURES
============================================================================ */
CREATE OR ALTER PROCEDURE dbo.usp_UserRestaurants_List
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        ur.UserRestaurantId,
        r.RestaurantId,
        r.RestaurantName,
        ur.RoleId,
        ro.RoleName AS Role,
        ur.IsDefaultRestaurant,
        s.SubscriptionId,
        s.Status AS SubscriptionStatus,
        s.EndDate AS SubscriptionEndDate,
        sp.PlanCode,
        sp.PlanName
    FROM dbo.UserRestaurants ur
    INNER JOIN dbo.Restaurants r ON r.RestaurantId=ur.RestaurantId AND r.IsDeleted=0 AND r.IsActive=1
    INNER JOIN dbo.Roles ro ON ro.RoleId=ur.RoleId AND ro.IsDeleted=0
    OUTER APPLY
    (
        SELECT TOP(1) SubscriptionId,SubscriptionPlanId,Status,EndDate
        FROM dbo.Subscriptions
        WHERE RestaurantId=r.RestaurantId AND IsDeleted=0
        ORDER BY CreatedDate DESC,SubscriptionId DESC
    ) s
    LEFT JOIN dbo.SubscriptionPlans sp ON sp.SubscriptionPlanId=s.SubscriptionPlanId
    WHERE ur.UserId=@UserId AND ur.IsDeleted=0
    ORDER BY ur.IsDefaultRestaurant DESC,r.RestaurantName,r.RestaurantId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Restaurant_CreateForOwner
    @UserId INT,
    @Name NVARCHAR(160),
    @MobileNumber NVARCHAR(25),
    @Address NVARCHAR(500),
    @OpeningTime TIME(0),
    @ClosingTime TIME(0),
    @OperatingDays NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnerRoleId INT,@FreePlanId INT,@TrialDays INT,@RestaurantId INT,@SubscriptionId INT,@Now DATETIME2(0)=SYSUTCDATETIME();

    IF NOT EXISTS(SELECT 1 FROM dbo.Users WHERE UserId=@UserId AND IsActive=1 AND IsDeleted=0)
        THROW 51041,'Active owner account was not found.',1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.UserRestaurants ur
        INNER JOIN dbo.Roles ro ON ro.RoleId=ur.RoleId
        WHERE ur.UserId=@UserId AND ur.IsDeleted=0 AND ro.RoleName=N'Owner' AND ro.IsDeleted=0
    )
        THROW 51042,'Only an owner can create another restaurant.',1;

    SELECT @OwnerRoleId=RoleId
    FROM dbo.Roles
    WHERE RoleName=N'Owner' AND IsSystemRole=1 AND RestaurantId IS NULL AND IsDeleted=0;

    SELECT @FreePlanId=SubscriptionPlanId,@TrialDays=TrialDays
    FROM dbo.SubscriptionPlans
    WHERE PlanCode=N'FREE' AND IsActive=1 AND IsDeleted=0;

    IF @OwnerRoleId IS NULL OR @FreePlanId IS NULL OR @TrialDays IS NULL
        THROW 51043,'System Owner role or FREE plan is missing.',1;

    IF EXISTS(SELECT 1 FROM dbo.Restaurants WHERE IsDeleted=0 AND LOWER(LTRIM(RTRIM(RestaurantName)))=LOWER(LTRIM(RTRIM(@Name))))
        THROW 51044,'Restaurant name is already registered.',1;

    BEGIN TRY
        BEGIN TRANSACTION;
        INSERT dbo.Restaurants
        (
            RestaurantName,PhoneNumber,AddressLine1,AddressLine2,
            OpeningTime,ClosingTime,OperatingDaysJson,IsActive,
            CreatedBy,CreatedDate,IsDeleted
        )
        VALUES
        (
            LTRIM(RTRIM(@Name)),LTRIM(RTRIM(@MobileNumber)),
            LEFT(LTRIM(RTRIM(@Address)),250),
            NULLIF(SUBSTRING(LTRIM(RTRIM(@Address)),251,250),N''),
            @OpeningTime,@ClosingTime,@OperatingDays,1,@UserId,@Now,0
        );
        SET @RestaurantId=CONVERT(INT,SCOPE_IDENTITY());

        INSERT dbo.UserRestaurants
        (
            UserId,RestaurantId,RoleId,IsDefaultRestaurant,JoinedDate,
            CreatedBy,CreatedDate,IsDeleted
        )
        VALUES(@UserId,@RestaurantId,@OwnerRoleId,0,@Now,@UserId,@Now,0);

        INSERT dbo.Subscriptions
        (
            RestaurantId,SubscriptionPlanId,StartsDate,EndDate,Status,
            BillingCycle,Amount,AutoRenew,CreatedBy,CreatedDate,IsDeleted
        )
        VALUES
        (
            @RestaurantId,@FreePlanId,@Now,DATEADD(DAY,@TrialDays,@Now),
            N'Trial',N'Trial',0,0,@UserId,@Now,0
        );
        SET @SubscriptionId=CONVERT(INT,SCOPE_IDENTITY());

        INSERT dbo.SubscriptionAudit
        (
            SubscriptionId,RestaurantId,ActionType,OldValuesJson,NewValuesJson,
            ActionDate,CreatedBy,CreatedDate,IsDeleted
        )
        VALUES
        (
            @SubscriptionId,@RestaurantId,N'Created',NULL,
            (SELECT @SubscriptionId AS subscriptionId,@RestaurantId AS restaurantId,
                    @FreePlanId AS subscriptionPlanId,N'FREE' AS planCode,
                    @TrialDays AS trialDays,@Now AS startsDate,
                    DATEADD(DAY,@TrialDays,@Now) AS endDate,N'Trial' AS status
             FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),
            @Now,@UserId,@Now,0
        );

        COMMIT TRANSACTION;
        SELECT @RestaurantId AS RestaurantId,@Name AS RestaurantName,@SubscriptionId AS SubscriptionId;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Restaurant_Rename
    @UserId INT,
    @RestaurantId INT,
    @Name NVARCHAR(160)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.UserRestaurants ur
        INNER JOIN dbo.Roles ro ON ro.RoleId=ur.RoleId
        WHERE ur.UserId=@UserId AND ur.RestaurantId=@RestaurantId
          AND ur.IsDeleted=0 AND ro.RoleName=N'Owner' AND ro.IsDeleted=0
    )
    BEGIN
        SELECT 0 AS RowsAffected;
        RETURN;
    END;
    IF EXISTS
    (
        SELECT 1 FROM dbo.Restaurants
        WHERE RestaurantId<>@RestaurantId AND IsDeleted=0
          AND LOWER(LTRIM(RTRIM(RestaurantName)))=LOWER(LTRIM(RTRIM(@Name)))
    )
    BEGIN
        SELECT 0 AS RowsAffected;
        RETURN;
    END;
    UPDATE dbo.Restaurants
    SET RestaurantName=LTRIM(RTRIM(@Name)),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
    WHERE RestaurantId=@RestaurantId AND IsDeleted=0;
    SELECT @@ROWCOUNT AS RowsAffected;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Restaurant_SelectForUser
    @UserId INT,
    @RestaurantId INT,
    @TokenHash CHAR(64),
    @ExpiresAt DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Role NVARCHAR(60),@Name NVARCHAR(180);
    SELECT TOP(1) @Role=ro.RoleName,@Name=r.RestaurantName
    FROM dbo.UserRestaurants ur
    INNER JOIN dbo.Restaurants r ON r.RestaurantId=ur.RestaurantId AND r.IsDeleted=0 AND r.IsActive=1
    INNER JOIN dbo.Roles ro ON ro.RoleId=ur.RoleId AND ro.IsDeleted=0
    INNER JOIN dbo.Users u ON u.UserId=ur.UserId AND u.IsActive=1 AND u.IsDeleted=0
    WHERE ur.UserId=@UserId AND ur.RestaurantId=@RestaurantId AND ur.IsDeleted=0;
    IF @Role IS NULL
        THROW 51002,'Restaurant is not assigned to this account or is inactive.',1;
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE dbo.UserRestaurants
        SET IsDefaultRestaurant=0,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId AND IsDeleted=0 AND IsDefaultRestaurant=1;
        UPDATE dbo.UserRestaurants
        SET IsDefaultRestaurant=1,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId AND RestaurantId=@RestaurantId AND IsDeleted=0;
        INSERT dbo.RefreshTokens(UserId,TokenHash,ExpiresDate,CreatedBy,CreatedDate,IsDeleted)
        VALUES(@UserId,@TokenHash,@ExpiresAt,@UserId,SYSUTCDATETIME(),0);
        COMMIT TRANSACTION;
        SELECT u.UserId,u.FullName,u.Email,@Role AS Role,@Name AS Name
        FROM dbo.Users u WHERE u.UserId=@UserId AND u.IsActive=1 AND u.IsDeleted=0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

/* ============================================================================
   16. STAFF MANAGEMENT - current tenant-scoped INT contracts
============================================================================ */
CREATE OR ALTER PROCEDURE dbo.usp_Staff_ListPaged
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @Search NVARCHAR(150) = NULL,
    @RestaurantId INT,
    @ActorRole NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 25 WHEN @PageSize > 101 THEN 101 ELSE @PageSize END;

    SELECT U.UserId, U.FullName, U.Email, U.MobileNumber, R.RoleName AS Role, U.IsActive
    FROM dbo.Users U
    INNER JOIN dbo.UserRestaurants UR ON UR.UserId = U.UserId
        AND UR.RestaurantId = @RestaurantId AND UR.IsDeleted = 0
    INNER JOIN dbo.Roles R ON R.RoleId = UR.RoleId AND R.IsDeleted = 0
    WHERE U.IsDeleted = 0
      AND R.RoleName IN (N'Manager', N'Staff')
      AND (@ActorRole = N'Owner' OR R.RoleName = N'Staff')
      AND (@Search IS NULL OR U.FullName LIKE N'%' + @Search + N'%'
           OR U.Email LIKE N'%' + @Search + N'%' OR U.MobileNumber LIKE N'%' + @Search + N'%')
    ORDER BY U.FullName, U.UserId
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Create
    @FullName NVARCHAR(150), @Email NVARCHAR(256), @MobileNumber NVARCHAR(25),
    @PasswordHash NVARCHAR(500), @RoleName NVARCHAR(60), @RestaurantId INT, @CreatedBy INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @RoleId INT, @UserId INT;
    SELECT @RoleId = RoleId FROM dbo.Roles WHERE RoleName = @RoleName AND IsDeleted = 0;
    IF @RoleId IS NULL OR @RoleName NOT IN (N'Manager', N'Staff')
    BEGIN SELECT 3 AS ResultCode; RETURN; END;
    IF EXISTS (SELECT 1 FROM dbo.Users WHERE IsDeleted = 0 AND
        (Email = @Email OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)))
    BEGIN SELECT 2 AS ResultCode; RETURN; END;

    BEGIN TRANSACTION;
    INSERT dbo.Users(FullName, Email, MobileNumber, PasswordHash, IsEmailVerified,
        IsActive, CreatedBy, CreatedDate, IsDeleted)
    VALUES(@FullName, @Email, @MobileNumber, @PasswordHash, 0, 1, @CreatedBy, SYSUTCDATETIME(), 0);
    SET @UserId = CONVERT(INT, SCOPE_IDENTITY());

    INSERT dbo.UserRestaurants(UserId, RestaurantId, RoleId, IsDefaultRestaurant,
        JoinedDate, CreatedBy, CreatedDate, IsDeleted)
    VALUES(@UserId, @RestaurantId, @RoleId, 0, SYSUTCDATETIME(), @CreatedBy, SYSUTCDATETIME(), 0);
    COMMIT TRANSACTION;
    SELECT 1 AS ResultCode, @UserId AS UserId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Update
    @UserId INT, @FullName NVARCHAR(150), @Email NVARCHAR(256), @MobileNumber NVARCHAR(25),
    @RoleName NVARCHAR(60), @IsActive BIT, @RestaurantId INT, @UpdatedBy INT, @ActorRole NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @RoleId INT, @TargetRole NVARCHAR(60);
    SELECT @RoleId = RoleId FROM dbo.Roles WHERE RoleName = @RoleName AND IsDeleted = 0;
    SELECT @TargetRole = R.RoleName
    FROM dbo.UserRestaurants UR
    INNER JOIN dbo.Roles R ON R.RoleId = UR.RoleId AND R.IsDeleted = 0
    WHERE UR.UserId = @UserId AND UR.RestaurantId = @RestaurantId AND UR.IsDeleted = 0;

    IF @TargetRole IS NULL OR @TargetRole NOT IN (N'Manager', N'Staff')
    BEGIN SELECT 0 AS ResultCode; RETURN; END;
    IF @RoleId IS NULL OR @RoleName NOT IN (N'Manager', N'Staff')
       OR (@ActorRole = N'Manager' AND (@TargetRole <> N'Staff' OR @RoleName <> N'Staff'))
    BEGIN SELECT 3 AS ResultCode; RETURN; END;
    IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserId <> @UserId AND IsDeleted = 0 AND
        (Email = @Email OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)))
    BEGIN SELECT 2 AS ResultCode; RETURN; END;

    BEGIN TRANSACTION;
    UPDATE dbo.Users SET FullName=@FullName, Email=@Email, MobileNumber=@MobileNumber,
        IsActive=@IsActive, UpdatedBy=@UpdatedBy, UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND IsDeleted=0;

    UPDATE dbo.UserRestaurants SET RoleId=@RoleId, UpdatedBy=@UpdatedBy, UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND RestaurantId=@RestaurantId AND IsDeleted=0;
    COMMIT TRANSACTION;
    SELECT 1 AS ResultCode;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Delete
    @UserId INT, @RestaurantId INT, @DeletedBy INT, @ActorRole NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @TargetRole NVARCHAR(60);
    SELECT @TargetRole=R.RoleName
    FROM dbo.UserRestaurants UR
    INNER JOIN dbo.Roles R ON R.RoleId=UR.RoleId AND R.IsDeleted=0
    WHERE UR.UserId=@UserId AND UR.RestaurantId=@RestaurantId AND UR.IsDeleted=0;

    IF @TargetRole IS NULL OR @TargetRole NOT IN (N'Manager', N'Staff')
    BEGIN SELECT 0 AS ResultCode; RETURN; END;
    IF @ActorRole=N'Manager' AND @TargetRole<>N'Staff'
    BEGIN SELECT 3 AS ResultCode; RETURN; END;

    BEGIN TRANSACTION;
    UPDATE dbo.UserRestaurants SET IsDeleted=1, DeletedBy=@DeletedBy, DeletedDate=SYSUTCDATETIME(),
        UpdatedBy=@DeletedBy, UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND RestaurantId=@RestaurantId AND IsDeleted=0;

    IF NOT EXISTS (SELECT 1 FROM dbo.UserRestaurants WHERE UserId=@UserId AND IsDeleted=0)
        UPDATE dbo.Users SET IsActive=0, UpdatedBy=@DeletedBy, UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId;
    COMMIT TRANSACTION;
    SELECT 1 AS ResultCode;
END;
GO

/* ============================================================================
   17. KOT + INVENTORY - current INT contracts
============================================================================ */
CREATE OR ALTER PROCEDURE dbo.usp_KitchenTickets_ListPaged
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @Status NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 25 WHEN @PageSize > 501 THEN 501 ELSE @PageSize END;

    ;WITH TicketRows AS
    (
        SELECT
            kt.KitchenTicketId AS TicketId,
            kt.OrderId,
            kt.TicketNumber,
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
            kt.KitchenTicketId, kt.OrderId, kt.TicketNumber, o.OrderNumber, o.OrderType,
            o.RestaurantTableId, rt.TableName, kt.TicketStatus,
            kt.CreatedDate, kt.UpdatedDate
    )
    SELECT
        TicketId, OrderId, TicketNumber, OrderNumber, OrderType, TableId, Location,
        Status, CreatedAt, UpdatedAt, COALESCE(Items, N'') AS Items
    FROM TicketRows
    ORDER BY CreatedAt DESC, TicketId DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_KitchenTicket_UpdateStatus
    @TicketId INT,
    @Status NVARCHAR(30),
    @UpdatedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @RestaurantId INT = TRY_CONVERT(INT, SESSION_CONTEXT(N'RestaurantId'));
    DECLARE @CurrentStatus NVARCHAR(30), @OrderId INT, @TableId INT, @Now DATETIME2(0)=SYSUTCDATETIME();

    SELECT @CurrentStatus=kt.TicketStatus,@OrderId=kt.OrderId,@TableId=o.RestaurantTableId
    FROM dbo.KitchenTickets kt
    INNER JOIN dbo.Orders o ON o.OrderId=kt.OrderId AND o.RestaurantId=kt.RestaurantId AND o.IsDeleted=0
    WHERE kt.KitchenTicketId=@TicketId AND kt.RestaurantId=@RestaurantId AND kt.IsDeleted=0;

    IF @CurrentStatus IS NULL
    BEGIN SELECT CAST(0 AS INT) AS UpdatedRows,N'NotFound' AS Outcome; RETURN; END;

    IF @Status=N'Cancelled' AND EXISTS
    (
        SELECT 1 FROM dbo.Bills
        WHERE OrderId=@OrderId AND RestaurantId=@RestaurantId AND IsDeleted=0 AND AmountPaid>0
    )
    BEGIN SELECT CAST(0 AS INT) AS UpdatedRows,N'PaymentExists' AS Outcome; RETURN; END;

    IF NOT
    (
        (@CurrentStatus=N'New' AND @Status IN(N'Preparing',N'Cancelled'))
        OR (@CurrentStatus=N'Preparing' AND @Status IN(N'Ready',N'Cancelled'))
        OR (@CurrentStatus=N'Ready' AND @Status IN(N'Served',N'Cancelled'))
    )
    BEGIN SELECT CAST(0 AS INT) AS UpdatedRows,N'InvalidTransition' AS Outcome; RETURN; END;

    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE dbo.KitchenTickets
        SET TicketStatus=@Status,
            StartedDate=CASE WHEN @Status=N'Preparing' AND StartedDate IS NULL THEN @Now ELSE StartedDate END,
            CompletedDate=CASE WHEN @Status IN(N'Served',N'Cancelled') THEN @Now ELSE CompletedDate END,
            UpdatedBy=@UpdatedBy,UpdatedDate=@Now
        WHERE KitchenTicketId=@TicketId AND RestaurantId=@RestaurantId
          AND IsDeleted=0 AND TicketStatus=@CurrentStatus;

        DECLARE @UpdatedRows INT=@@ROWCOUNT;
        IF @UpdatedRows=1
        BEGIN
            UPDATE dbo.Orders
            SET OrderStatus=CASE
                    WHEN @Status=N'Served' AND EXISTS
                    (
                        SELECT 1 FROM dbo.Bills b
                        WHERE b.OrderId=@OrderId AND b.RestaurantId=@RestaurantId AND b.IsDeleted=0
                          AND b.BillStatus=N'Paid' AND b.AmountPaid>=b.TotalAmount
                    ) THEN N'Completed'
                    ELSE @Status
                END,
                UpdatedBy=@UpdatedBy,UpdatedDate=@Now
            WHERE OrderId=@OrderId AND RestaurantId=@RestaurantId AND IsDeleted=0;

            IF @Status=N'Cancelled'
            BEGIN
                UPDATE dbo.Bills
                SET BillStatus=N'Cancelled',UpdatedBy=@UpdatedBy,UpdatedDate=@Now
                WHERE OrderId=@OrderId AND RestaurantId=@RestaurantId
                  AND IsDeleted=0 AND AmountPaid=0 AND BillStatus=N'Unpaid';
            END;

            IF @TableId IS NOT NULL
            BEGIN
                UPDATE dbo.RestaurantTables
                SET TableStatus=CASE
                        WHEN @Status=N'Cancelled' THEN N'Available'
                        WHEN @Status=N'Served' AND EXISTS
                        (
                            SELECT 1 FROM dbo.Bills b
                            WHERE b.OrderId=@OrderId AND b.RestaurantId=@RestaurantId AND b.IsDeleted=0
                              AND b.BillStatus=N'Paid' AND b.AmountPaid>=b.TotalAmount
                        ) THEN N'Available'
                        ELSE @Status
                    END,
                    UpdatedBy=@UpdatedBy,UpdatedDate=@Now
                WHERE RestaurantTableId=@TableId AND RestaurantId=@RestaurantId AND IsDeleted=0;
            END;
        END;
        COMMIT TRANSACTION;
        SELECT @UpdatedRows AS UpdatedRows,CASE WHEN @UpdatedRows=1 THEN N'Updated' ELSE N'Conflict' END AS Outcome;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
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

/* ============================================================================
   18. AUTH / RESTAURANT / FLOOR & TABLE UNIQUE INDEXES
   Soft-deleted names can be reused; active names remain unique per restaurant.
============================================================================ */
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Users') AND name=N'UX_Users_Email_Active')
 CREATE UNIQUE INDEX UX_Users_Email_Active ON dbo.Users(Email) WHERE IsDeleted=0;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Users') AND name=N'UX_Users_Mobile_Active')
 CREATE UNIQUE INDEX UX_Users_Mobile_Active ON dbo.Users(MobileNumber) WHERE MobileNumber IS NOT NULL AND IsDeleted=0;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Restaurants') AND name=N'UX_Restaurants_Name_Active')
 CREATE UNIQUE INDEX UX_Restaurants_Name_Active ON dbo.Restaurants(RestaurantNameNormalized) WHERE IsDeleted=0;

IF EXISTS
(
    SELECT 1 FROM dbo.Floors
    WHERE IsDeleted=0
    GROUP BY RestaurantId,FloorName
    HAVING COUNT_BIG(*)>1
)
    THROW 51026,'Duplicate active floor names exist within a restaurant. Resolve duplicates before applying floor uniqueness.',1;

IF EXISTS
(
    SELECT 1 FROM dbo.RestaurantTables
    WHERE IsDeleted=0
    GROUP BY RestaurantId,TableName
    HAVING COUNT_BIG(*)>1
)
    THROW 51027,'Duplicate active table names exist within a restaurant. Resolve duplicates before applying table uniqueness.',1;

/* Remove the old unconditional unique constraints, if present. */
IF EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.Floors') AND name=N'UQ_Floors_Restaurant_Name')
    ALTER TABLE dbo.Floors DROP CONSTRAINT UQ_Floors_Restaurant_Name;
IF EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.RestaurantTables') AND name=N'UQ_RestaurantTables_Restaurant_Table')
    ALTER TABLE dbo.RestaurantTables DROP CONSTRAINT UQ_RestaurantTables_Restaurant_Table;

IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Floors') AND name=N'UX_Floors_Restaurant_FloorName_Active')
    CREATE UNIQUE INDEX UX_Floors_Restaurant_FloorName_Active
        ON dbo.Floors(RestaurantId,FloorName) WHERE IsDeleted=0;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RestaurantTables') AND name=N'UX_RestaurantTables_Restaurant_TableName_Active')
    CREATE UNIQUE INDEX UX_RestaurantTables_Restaurant_TableName_Active
        ON dbo.RestaurantTables(RestaurantId,TableName) WHERE IsDeleted=0;
GO

/* ============================================================================
   19. PERMISSION CATALOG - insert missing rows only; no MERGE/overwrites
============================================================================ */
DECLARE @Modules TABLE(ModuleName NVARCHAR(80) PRIMARY KEY);
INSERT @Modules VALUES
(N'Dashboard'),(N'Tables'),(N'POS Billing'),(N'KOT'),(N'Reservations'),
(N'Inventory'),(N'Reports'),(N'Customers'),(N'Staff Management'),(N'Settings');
INSERT dbo.Permissions(PermissionCode,PermissionName,ModuleName,CreatedDate,IsDeleted)
SELECT m.ModuleName+N'.'+a.ActionName,a.ActionName+N' '+m.ModuleName,m.ModuleName,SYSUTCDATETIME(),0
FROM @Modules m CROSS JOIN (VALUES(N'View'),(N'Add'),(N'Edit'),(N'Delete')) a(ActionName)
WHERE NOT EXISTS(SELECT 1 FROM dbo.Permissions p WHERE p.PermissionCode=m.ModuleName+N'.'+a.ActionName AND p.IsDeleted=0);
GO



/* ============================================================================
   21. IN-APP NOTIFICATIONS
   Restaurant-wide events are stored once; read state is tracked per user.
============================================================================ */
IF OBJECT_ID(N'dbo.Notifications',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notifications
    (
        NotificationId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
        RestaurantId INT NOT NULL,
        NotificationType NVARCHAR(40) NOT NULL,
        Title NVARCHAR(120) NOT NULL,
        Message NVARCHAR(500) NOT NULL,
        RelatedEntityType NVARCHAR(40) NULL,
        RelatedEntityId INT NULL,
        CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Notifications_CreatedDate DEFAULT(SYSUTCDATETIME()),
        IsDeleted BIT NOT NULL CONSTRAINT DF_Notifications_IsDeleted DEFAULT(0),
        CONSTRAINT FK_Notifications_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId)
    );
END;
GO
IF OBJECT_ID(N'dbo.NotificationReads',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationReads
    (
        NotificationReadId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NotificationReads PRIMARY KEY,
        NotificationId BIGINT NOT NULL,
        UserId INT NOT NULL,
        ReadDate DATETIME2(0) NOT NULL CONSTRAINT DF_NotificationReads_ReadDate DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT FK_NotificationReads_Notifications FOREIGN KEY(NotificationId) REFERENCES dbo.Notifications(NotificationId),
        CONSTRAINT FK_NotificationReads_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT UQ_NotificationReads_Notification_User UNIQUE(NotificationId,UserId)
    );
END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Notifications') AND name=N'IX_Notifications_Restaurant_Created')
    CREATE INDEX IX_Notifications_Restaurant_Created ON dbo.Notifications(RestaurantId,CreatedDate DESC,NotificationId DESC) INCLUDE(NotificationType,Title,RelatedEntityType,RelatedEntityId) WHERE IsDeleted=0;
GO

CREATE OR ALTER TRIGGER dbo.tr_Orders_Notifications_Insert
ON dbo.Orders
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Notifications(RestaurantId,NotificationType,Title,Message,RelatedEntityType,RelatedEntityId)
    SELECT i.RestaurantId,N'Order',N'New order received',
           CONCAT(N'Order ',i.OrderNumber,N' has been placed.'),
           N'Order',i.OrderId
    FROM inserted i
    WHERE i.IsDeleted=0;
END;
GO

CREATE OR ALTER TRIGGER dbo.tr_KitchenTickets_Notifications
ON dbo.KitchenTickets
AFTER INSERT,UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Notifications(RestaurantId,NotificationType,Title,Message,RelatedEntityType,RelatedEntityId)
    SELECT i.RestaurantId,
           CASE WHEN d.KitchenTicketId IS NULL THEN N'KOT' ELSE N'KOT Status' END,
           CASE WHEN d.KitchenTicketId IS NULL THEN N'New KOT generated' ELSE N'KOT status updated' END,
           CONCAT(N'Kitchen ticket ',COALESCE(i.TicketNumber,CONCAT(N'#',i.KitchenTicketId)),N' is ',i.TicketStatus,N'.'),
           N'KOT',i.KitchenTicketId
    FROM inserted i
    LEFT JOIN deleted d ON d.KitchenTicketId=i.KitchenTicketId
    WHERE i.IsDeleted=0
      AND (d.KitchenTicketId IS NULL OR ISNULL(d.TicketStatus,N'')<>ISNULL(i.TicketStatus,N''));
END;
GO

CREATE OR ALTER TRIGGER dbo.tr_Reservations_Notifications
ON dbo.Reservations
AFTER INSERT,UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Notifications(RestaurantId,NotificationType,Title,Message,RelatedEntityType,RelatedEntityId)
    SELECT i.RestaurantId,
           CASE WHEN d.ReservationId IS NULL THEN N'Reservation' ELSE N'Reservation Status' END,
           CASE WHEN d.ReservationId IS NULL THEN N'New reservation received' ELSE N'Reservation updated' END,
           CONCAT(i.GuestName,N' - ',CONVERT(NVARCHAR(10),i.ReservationDate,120),N' ',CONVERT(NVARCHAR(5),i.ReservationTime),N' (',i.ReservationStatus,N').'),
           N'Reservation',i.ReservationId
    FROM inserted i
    LEFT JOIN deleted d ON d.ReservationId=i.ReservationId
    WHERE i.IsDeleted=0
      AND (d.ReservationId IS NULL OR ISNULL(d.ReservationStatus,N'')<>ISNULL(i.ReservationStatus,N''));
END;
GO

CREATE OR ALTER TRIGGER dbo.tr_Payments_Notifications_Insert
ON dbo.Payments
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Notifications(RestaurantId,NotificationType,Title,Message,RelatedEntityType,RelatedEntityId)
    SELECT i.RestaurantId,N'Payment',N'Payment received',
           CONCAT(N'Payment of ',FORMAT(i.Amount,N'N2'),N' received by ',i.PaymentMethod,N'.'),
           N'Bill',i.BillId
    FROM inserted i
    WHERE i.IsDeleted=0 AND i.PaymentStatus=N'Completed';
END;
GO

CREATE OR ALTER TRIGGER dbo.tr_StockMovements_LowStock_Notification
ON dbo.StockMovements
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Notifications(RestaurantId,NotificationType,Title,Message,RelatedEntityType,RelatedEntityId)
    SELECT i.RestaurantId,N'Low Stock',N'Low stock alert',
           CONCAT(item.ItemName,N' is running low. Current stock: ',CONVERT(NVARCHAR(40),item.CurrentStock),N' ',item.UnitName,N'.'),
           N'Inventory',item.InventoryItemId
    FROM inserted i
    INNER JOIN dbo.InventoryItems item
        ON item.InventoryItemId=i.InventoryItemId AND item.RestaurantId=i.RestaurantId
    WHERE i.IsDeleted=0 AND item.IsDeleted=0 AND item.IsActive=1
      AND item.CurrentStock<=item.ReorderLevel
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.Notifications n
          WHERE n.RestaurantId=i.RestaurantId AND n.RelatedEntityType=N'Inventory'
            AND n.RelatedEntityId=item.InventoryItemId AND n.NotificationType=N'Low Stock'
            AND n.CreatedDate>=DATEADD(HOUR,-24,SYSUTCDATETIME()) AND n.IsDeleted=0
      );
END;
GO


/* ============================================================================
   22. FINAL VERIFICATION SUMMARY
   This section intentionally runs after notification tables and triggers.
============================================================================ */
SELECT DB_NAME() AS DatabaseName,
       (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0) AS UserTableCount,
       (SELECT COUNT(*) FROM sys.procedures WHERE is_ms_shipped=0) AS StoredProcedureCount,
       (SELECT COUNT(*) FROM sys.triggers WHERE parent_class=1 AND is_ms_shipped=0) AS DmlTriggerCount,
       (SELECT COUNT(*) FROM sys.indexes WHERE index_id>0 AND is_hypothetical=0 AND name IS NOT NULL) AS NamedIndexCount;
SELECT name AS TableName FROM sys.tables WHERE is_ms_shipped=0 ORDER BY name;
SELECT name AS ProcedureName FROM sys.procedures WHERE is_ms_shipped=0 ORDER BY name;
SELECT name AS IndexName,OBJECT_NAME(object_id) AS TableName,is_unique,is_disabled
FROM sys.indexes WHERE index_id>0 AND is_hypothetical=0 ORDER BY TableName,IndexName;
SELECT name AS TriggerName,OBJECT_NAME(parent_id) AS ParentTable,is_disabled
FROM sys.triggers WHERE parent_class=1 AND is_ms_shipped=0 ORDER BY ParentTable,TriggerName;
PRINT 'swapDigitDb complete INT alignment script finished. Review all verification result sets before API testing.';
GO


/* ============================================================================
   FINAL POST-INSTALL VERIFICATION
   All expected objects should report OK; investigate any MISSING/DISABLED row.
============================================================================ */

/*
  DatabaseScript02 - post-install object verification
  Read-only: reports missing tables, procedures, indexes and triggers.
  Target: swapDigitDb
*/
USE [swapDigitDb];
GO
SET NOCOUNT ON;
DECLARE @ExpectedTables TABLE(ObjectName SYSNAME PRIMARY KEY);
INSERT @ExpectedTables VALUES
(N'Users'),
(N'Roles'),
(N'Permissions'),
(N'RolePermissions'),
(N'Restaurants'),
(N'UserRestaurants'),
(N'SubscriptionPlans'),
(N'Subscriptions'),
(N'SubscriptionAudit'),
(N'RestaurantSettings'),
(N'Categories'),
(N'Products'),
(N'Floors'),
(N'RestaurantTables'),
(N'Orders'),
(N'OrderItems'),
(N'Bills'),
(N'Payments'),
(N'KitchenTickets'),
(N'Reservations'),
(N'InventoryCategories'),
(N'InventoryItems'),
(N'StockMovements'),
(N'Suppliers'),
(N'PurchaseOrders'),
(N'PurchaseOrderItems'),
(N'SupportTickets'),
(N'SupportTicketMessages'),
(N'AuditLogs'),
(N'RefreshTokens'),
(N'PasswordResetCodes'),
(N'Notifications'),
(N'NotificationReads');

DECLARE @ExpectedProcedures TABLE(ObjectName SYSNAME PRIMARY KEY);
INSERT @ExpectedProcedures VALUES
(N'usp_Auth_RegisterOwner'),
(N'usp_Auth_LoginUser'),
(N'usp_Auth_GetUserRestaurants'),
(N'usp_Auth_CreateRefreshToken'),
(N'usp_Auth_GetPasswordRecord'),
(N'usp_Auth_ChangePassword'),
(N'usp_Auth_GetUserIdByEmail'),
(N'usp_Auth_StartPasswordReset'),
(N'usp_Auth_ResetPassword'),
(N'usp_Auth_RotateRefreshToken'),
(N'usp_Auth_GetMe'),
(N'usp_Auth_Logout'),
(N'usp_Dashboard_Summary'),
(N'usp_Dashboard_Sales'),
(N'usp_Dashboard_TopProducts'),
(N'usp_Reservations_GetById'),
(N'usp_Reservations_List'),
(N'usp_Reservations_Create'),
(N'usp_Reservations_Update'),
(N'usp_Reservations_UpdateStatus'),
(N'usp_Reservations_Delete'),
(N'usp_Reports_Summary'),
(N'usp_Reports_PaymentBreakdown'),
(N'usp_Reports_OrderStatuses'),
(N'usp_Reports_StaffPerformance'),
(N'usp_UserRestaurants_List'),
(N'usp_Restaurant_CreateForOwner'),
(N'usp_Restaurant_Rename'),
(N'usp_Restaurant_SelectForUser'),
(N'usp_Staff_ListPaged'),
(N'usp_Staff_Create'),
(N'usp_Staff_Update'),
(N'usp_Staff_Delete'),
(N'usp_KitchenTickets_ListPaged'),
(N'usp_KitchenTicket_UpdateStatus'),
(N'usp_InventoryItems_ListPaged'),
(N'usp_StockMovements_ListPaged');

DECLARE @ExpectedIndexes TABLE(ObjectName SYSNAME, ParentTable SYSNAME, PRIMARY KEY(ObjectName,ParentTable));
INSERT @ExpectedIndexes VALUES
(N'UX_Restaurants_Name_Active',N'Restaurants'),
(N'UX_Roles_System_RoleName',N'Roles'),
(N'UX_Roles_Restaurant_RoleName',N'Roles'),
(N'UX_Users_Email_Active',N'Users'),
(N'UX_Restaurants_RestaurantCode_Active',N'Restaurants'),
(N'UX_Users_Mobile_Active',N'Users'),
(N'IX_UserRestaurants_UserId',N'UserRestaurants'),
(N'IX_UserRestaurants_RestaurantId',N'UserRestaurants'),
(N'IX_Subscriptions_Restaurant_Status',N'Subscriptions'),
(N'IX_Categories_Restaurant',N'Categories'),
(N'IX_Products_Restaurant_Category',N'Products'),
(N'IX_Floors_Restaurant',N'Floors'),
(N'IX_RestaurantTables_Restaurant_Floor',N'RestaurantTables'),
(N'UX_Floors_Restaurant_FloorName_Active',N'Floors'),
(N'UX_RestaurantTables_Restaurant_TableName_Active',N'RestaurantTables'),
(N'IX_Orders_Restaurant_Date',N'Orders'),
(N'IX_OrderItems_OrderId',N'OrderItems'),
(N'IX_Bills_Restaurant_Date',N'Bills'),
(N'IX_Payments_Restaurant_Date',N'Payments'),
(N'IX_KitchenTickets_Restaurant_Status',N'KitchenTickets'),
(N'IX_Reservations_Restaurant_Date',N'Reservations'),
(N'IX_InventoryItems_Restaurant_Name',N'InventoryItems'),
(N'IX_StockMovements_Restaurant_Item_Date',N'StockMovements'),
(N'IX_Suppliers_Restaurant_Name',N'Suppliers'),
(N'IX_PurchaseOrders_Restaurant_Date',N'PurchaseOrders'),
(N'IX_SupportTickets_Restaurant_Status',N'SupportTickets'),
(N'IX_RefreshTokens_User_Expiry',N'RefreshTokens'),
(N'IX_AuditLogs_Restaurant_Date',N'AuditLogs'),
(N'IX_Subscriptions_Restaurant_CreatedDate',N'Subscriptions'),
(N'IX_SubscriptionAudit_Restaurant_ActionDate',N'SubscriptionAudit'),
(N'IX_Subscriptions_Restaurant_History',N'Subscriptions'),
(N'IX_Notifications_Restaurant_Created',N'Notifications');

DECLARE @ExpectedTriggers TABLE(ObjectName SYSNAME PRIMARY KEY);
INSERT @ExpectedTriggers VALUES
(N'tr_Orders_Notifications_Insert'),
(N'tr_KitchenTickets_Notifications'),
(N'tr_Reservations_Notifications'),
(N'tr_Payments_Notifications_Insert'),
(N'tr_StockMovements_LowStock_Notification');

SELECT N'TABLE' AS ObjectType,ObjectName,NULL AS ParentTable,
       CASE WHEN OBJECT_ID(N'dbo.'+ObjectName,N'U') IS NULL THEN N'MISSING' ELSE N'OK' END AS Status
FROM @ExpectedTables
UNION ALL
SELECT N'PROCEDURE',ObjectName,NULL,
       CASE WHEN OBJECT_ID(N'dbo.'+ObjectName,N'P') IS NULL THEN N'MISSING' ELSE N'OK' END
FROM @ExpectedProcedures
UNION ALL
SELECT N'INDEX',e.ObjectName,e.ParentTable,
       CASE WHEN i.index_id IS NULL THEN N'MISSING' WHEN i.is_disabled=1 THEN N'DISABLED' ELSE N'OK' END
FROM @ExpectedIndexes e
LEFT JOIN sys.indexes i ON i.object_id=OBJECT_ID(N'dbo.'+e.ParentTable) AND i.name=e.ObjectName
UNION ALL
SELECT N'TRIGGER',ObjectName,NULL,
       CASE WHEN OBJECT_ID(N'dbo.'+ObjectName,N'TR') IS NULL THEN N'MISSING'
            WHEN OBJECTPROPERTY(OBJECT_ID(N'dbo.'+ObjectName),N'ExecIsTriggerDisabled')=1 THEN N'DISABLED'
            ELSE N'OK' END
FROM @ExpectedTriggers
ORDER BY ObjectType,ObjectName;

SELECT
  (SELECT COUNT(*) FROM @ExpectedTables) AS ExpectedTables,
  (SELECT COUNT(*) FROM @ExpectedProcedures) AS ExpectedStoredProcedures,
  (SELECT COUNT(*) FROM @ExpectedIndexes) AS ExpectedNamedIndexes,
  (SELECT COUNT(*) FROM @ExpectedTriggers) AS ExpectedTriggers,
  (SELECT COUNT(*) FROM @ExpectedTables t WHERE OBJECT_ID(N'dbo.'+t.ObjectName,N'U') IS NOT NULL) AS FoundTables,
  (SELECT COUNT(*) FROM @ExpectedProcedures p WHERE OBJECT_ID(N'dbo.'+p.ObjectName,N'P') IS NOT NULL) AS FoundStoredProcedures,
  (SELECT COUNT(*) FROM @ExpectedIndexes e JOIN sys.indexes i ON i.object_id=OBJECT_ID(N'dbo.'+e.ParentTable) AND i.name=e.ObjectName AND i.is_disabled=0) AS FoundEnabledIndexes,
  (SELECT COUNT(*) FROM @ExpectedTriggers t WHERE OBJECT_ID(N'dbo.'+t.ObjectName,N'TR') IS NOT NULL AND OBJECTPROPERTY(OBJECT_ID(N'dbo.'+t.ObjectName),N'ExecIsTriggerDisabled')=0) AS FoundTriggers;
GO

/* Floor/Table API contract: these are the exact column names used by RestaurantController. */
SELECT N'FLOOR_TABLE_COLUMN' AS ObjectType, v.TableName, v.ColumnName,
       CASE WHEN COL_LENGTH(N'dbo.'+v.TableName,v.ColumnName) IS NULL THEN N'MISSING' ELSE N'OK' END AS Status
FROM (VALUES
    (N'Floors',N'FloorId'),(N'Floors',N'RestaurantId'),(N'Floors',N'FloorName'),
    (N'Floors',N'SortOrder'),(N'Floors',N'IsActive'),(N'Floors',N'IsDeleted'),
    (N'RestaurantTables',N'RestaurantTableId'),(N'RestaurantTables',N'RestaurantId'),
    (N'RestaurantTables',N'FloorId'),(N'RestaurantTables',N'TableName'),
    (N'RestaurantTables',N'Capacity'),(N'RestaurantTables',N'TableStatus'),
    (N'RestaurantTables',N'IsDeleted')
) v(TableName,ColumnName)
ORDER BY v.TableName,v.ColumnName;

GO
PRINT 'DatabaseScript02 verification completed. Resolve any MISSING or DISABLED objects and review Floor/Table schema checks before API E2E testing.';
GO
