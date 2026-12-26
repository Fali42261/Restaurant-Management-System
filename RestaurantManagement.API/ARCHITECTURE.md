# API architecture

## Request flow

`Controller -> Module Service -> Module Repository -> ISqlRepository -> SqlDataAccess -> SQL Server`

- **Controllers** own HTTP routes, authorization attributes, request binding and HTTP response mapping. They must not contain SQL statements or business workflows.
- **Module Services** own validation, business rules, orchestration and transaction-level workflows.
- **Module Repositories** own SQL statements and stored-procedure calls for their bounded module. They are exposed through interfaces and registered with dependency injection.
- **Infrastructure/ISqlRepository.cs** defines the low-level parameterized SQL execution contract.
- **Infrastructure/SqlRepository.cs** implements that contract through `SqlDataAccess`.
- **Infrastructure/SqlDataAccess.cs** owns short-lived SQL connections, command execution, cancellation support and per-connection RestaurantId/UserId session context.
- **Infrastructure/SqlConnectionFactory.cs** creates SQL Server connections.

## Current module migration status

- **Auth:** Existing AuthController -> AuthBusinessLogic -> AuthDataAccess separation is retained. It still needs to be aligned with the new repository interfaces.
- **FloorTable:** `FloorTableController` is in the global `Controllers` folder; `FloorTableService` and `IFloorTableRepository/FloorTableRepository` are in the global `Services` and `Repositories` folders.
- **Reports:** `ReportsController` delegates to `ReportsService`; `IReportsRepository/ReportsRepository` owns stored-procedure access.
- **Catalog:** Migrated to `CatalogController -> CatalogService -> ICatalogRepository/CatalogRepository -> ISqlRepository`. Controller now handles HTTP mapping only; validation and catalog workflows are in the service; SQL is in the repository.
- **Notifications:** Migrated to `NotificationsController -> NotificationService -> INotificationRepository/NotificationRepository -> ISqlRepository`. Controller handles HTTP mapping; read/unread workflows are in the service; SQL is in the repository.
- **Inventory:** Migrated to `InventoryController -> InventoryService -> IInventoryRepository/InventoryRepository -> ISqlRepository`. Stock validation and movement orchestration are in the service; SQL and stock transactions are in the repository.
- **Remaining modules to migrate:** Inventory, POS/Billing, Orders, Reservations, KOT, Restaurants, Roles, Settings/Subscriptions, Support and Users.

## Target folder layout

- `Controllers/`: HTTP endpoints only.
- `Services/`: module business rules and orchestration.
- `Repositories/`: module repository interfaces and SQL implementations.
- `Modules/`: domain entities and DTOs only; never put Controllers, Services or Repositories under Modules.

## Rules for future changes

1. Keep UI/API route templates, HTTP verbs, authorization roles, response envelopes and request/response field names backward-compatible unless a separately approved API contract change is required.
2. Keep UI and API branches separate.
3. Use parameterized SQL only. Do not concatenate user input into SQL.
4. Keep restaurant/user scoping in every repository query and preserve the SQL session context / row-level security behavior.
5. Do not change database scripts or schema as part of controller/service/repository refactoring unless a required migration is separately reviewed.
6. Add or update integration tests for each migrated module, including success, validation, not-found/conflict and tenant-isolation cases.
7. Do not mark a module complete until build and its integration tests pass.

## Infrastructure and operations

- `Configuration/AppSettings.cs`: typed centralized configuration.
- `Services/EmailService.cs`: SMTP password-reset delivery.
- `Database/`: manually executed SQL tables, indexes, views and procedures. Database object definitions stay out of C# source.
- Serilog writes daily files with 10 MB size rolling and a 30-file retention cap. Request bodies and credentials are not logged.
- Razorpay/live payment integration is postponed.
