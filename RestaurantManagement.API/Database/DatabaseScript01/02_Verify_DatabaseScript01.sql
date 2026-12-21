/*
  DatabaseScript01 - post-install object verification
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
PRINT 'DatabaseScript01 verification completed. Resolve any MISSING or DISABLED objects and review Floor/Table schema checks before API E2E testing.';
GO
