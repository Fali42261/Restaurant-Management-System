USE swapDigitDb;
GO
IF COL_LENGTH('dbo.Roles','RestaurantId') IS NULL ALTER TABLE dbo.Roles ADD RestaurantId INT NULL;
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name='FK_Roles_Restaurants') ALTER TABLE dbo.Roles ADD CONSTRAINT FK_Roles_Restaurants FOREIGN KEY(RestaurantId) REFERENCES dbo.Restaurants(RestaurantId);
GO
IF EXISTS(SELECT 1 FROM sys.key_constraints WHERE name='UQ_Roles_RoleName') ALTER TABLE dbo.Roles DROP CONSTRAINT UQ_Roles_RoleName;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Roles') AND name='UX_Roles_System_RoleName') CREATE UNIQUE INDEX UX_Roles_System_RoleName ON dbo.Roles(RoleName) WHERE IsSystemRole=1 AND IsDeleted=0;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Roles') AND name='UX_Roles_Restaurant_RoleName') CREATE UNIQUE INDEX UX_Roles_Restaurant_RoleName ON dbo.Roles(RestaurantId,RoleName) WHERE RestaurantId IS NOT NULL AND IsDeleted=0;
GO
MERGE dbo.Roles AS t USING (VALUES(N'Owner',N'Full access'),(N'Manager',N'Operational management'),(N'Staff',N'Staff access'),(N'Kitchen',N'Kitchen operations'),(N'Cashier',N'Billing operations')) s(RoleName,Description)
ON t.RoleName=s.RoleName AND t.IsSystemRole=1
WHEN MATCHED THEN UPDATE SET Description=s.Description,IsDeleted=0,RestaurantId=NULL
WHEN NOT MATCHED THEN INSERT(RoleName,Description,IsSystemRole,IsDeleted,CreatedDate) VALUES(s.RoleName,s.Description,1,0,SYSUTCDATETIME());
GO
DECLARE @Modules TABLE(ModuleName NVARCHAR(80));
INSERT @Modules VALUES(N'Dashboard'),(N'Tables'),(N'POS Billing'),(N'KOT'),(N'Reservations'),(N'Inventory'),(N'Reports'),(N'Customers'),(N'Staff Management'),(N'Settings');
INSERT dbo.Permissions(PermissionCode,PermissionName,ModuleName,CreatedDate,IsDeleted)
SELECT m.ModuleName+N'.'+a.ActionName,a.ActionName+N' '+m.ModuleName,m.ModuleName,SYSUTCDATETIME(),0
FROM @Modules m CROSS JOIN (VALUES(N'View'),(N'Add'),(N'Edit'),(N'Delete')) a(ActionName)
WHERE NOT EXISTS(SELECT 1 FROM dbo.Permissions p WHERE p.PermissionCode=m.ModuleName+N'.'+a.ActionName);
GO