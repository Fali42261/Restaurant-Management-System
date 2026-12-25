# API architecture and module boundaries

The API is being migrated to a feature-first modular structure. Controllers must remain thin HTTP adapters; validation and use-case orchestration belong in module services; SQL/procedure access belongs in module data-access/repository classes. Shared infrastructure is limited to cross-cutting concerns such as SQL connection/session context, authentication middleware, logging, configuration and common HTTP response helpers.

## Target structure

```text
RestaurantManagement.API/
├── Modules/
│   ├── Auth/
│   │   ├── Controllers/
│   │   ├── Services/
│   │   ├── DataAccess/
│   │   ├── DTOs/
│   │   └── Validators/
│   ├── Dashboard/
│   │   ├── Controllers/
│   │   └── Services/
│   ├── FloorTable/
│   │   ├── Controllers/
│   │   ├── Services/
│   │   ├── DataAccess/
│   │   └── DTOs/
│   ├── Reports/
│   │   ├── Controllers/
│   │   └── Services/
│   ├── Subscription/
│   │   ├── Controllers/
│   │   ├── Services/
│   │   └── DataAccess/
│   ├── Restaurants/
│   ├── Orders/
│   ├── Reservations/
│   ├── Kitchen/
│   ├── Billing/
│   ├── Catalog/
│   ├── Inventory/
│   ├── Notifications/
│   ├── Users/
│   ├── Roles/
│   ├── Settings/
│   └── Support/
├── Controllers/             # temporary legacy endpoints during migration
├── Infrastructure/          # SQL connection/session context and shared infrastructure
├── Configuration/
├── Common/
├── Models/                  # legacy contracts; migrate module DTOs without breaking API contracts
└── Database/                # DatabaseScript02 remains the installer source
```

## Rules

1. A module owns its controller, application/business service, data-access boundary, request/response contracts and validation.
2. Controllers must not contain SQL statements, stored-procedure names, transaction orchestration or domain rules.
3. A module must not call another module's private data-access implementation. Cross-module workflows use an explicit application service/interface.
4. Preserve current HTTP routes, authorization policies, response envelopes and database procedure contracts during the structural refactor unless a separately reviewed API version change is approved.
5. Keep parameterized SQL, restaurant/user session context, cancellation support and structured logging.
6. Do not modify DatabaseScript02 or production database objects merely to reorganize C# code.
7. Each module migration must build and pass its focused integration tests before the legacy implementation is removed.

## Migration status on this branch

- Auth: controller, business service, data access and email service moved under `Modules/Auth`; DI registrations updated.
- Dashboard: summary endpoint moved to `Modules/Dashboard`; its existing HTTP route `GET /api/v1/reports/dashboard` is intentionally preserved for current UI compatibility.
- Reports: stored-procedure calls moved into `Modules/Reports/Services/ReportsService.cs`; controller now delegates to that service.
- Floor/Table: moved into `Modules/FloorTable` with a dedicated controller and service. Floor/table validation, SQL operations and status rules now live in `FloorTableService`; legacy `RestaurantController` no longer owns the floor/table endpoints. Orders, Reservations, KOT and Billing still remain in that mixed legacy controller and must be split into their own modules.
- Subscription: no dedicated SubscriptionController/module has been identified in the current controller set; its endpoints and ownership must be traced from existing Settings/Restaurant endpoints before moving them.

## Verification gate

This branch is a work in progress. Do not call the API refactor complete until the .NET 10 Release build, API integration workflow, route compatibility checks and focused module tests all pass. The existing `DevApi` branch remains unchanged while this branch is reviewed.
