# DEVAPI2 — Fresh API Foundation

DEVAPI2 is an independent ASP.NET Core API foundation, not a copy of legacy DevApi.

## Projects
- RestaurantManagement.API: HTTP endpoints and composition root.
- RestaurantManagement.Application: use cases and persistence contracts.
- RestaurantManagement.Domain: domain entities and rules.
- RestaurantManagement.Infrastructure: SQL Server implementation and Unit of Work.

## Rules
1. Controllers remain thin; no SQL or business rules in controllers.
2. Application owns interfaces and use-case orchestration.
3. Infrastructure implements repositories and SQL persistence.
4. Multi-record writes use one scoped Unit of Work transaction; rollback on failure.
5. Add POS, Orders, KOT, Billing, Menu, Floor/Table and other modules incrementally with tests.
6. Keep credentials out of source control.

## Current phase
Fresh project structure, health endpoint, repository contract, SQL Unit of Work and CI build workflow. Restaurant modules and database schema have not yet been added.

## Build
`dotnet restore RestaurantManagement.API/RestaurantManagement.API.csproj`

`dotnet build RestaurantManagement.API/RestaurantManagement.API.csproj -c Release`

Health endpoints: `/health` and `/api/health`. Configure `ConnectionStrings__DefaultConnection` using environment variables or User Secrets when SQL-backed modules are introduced.