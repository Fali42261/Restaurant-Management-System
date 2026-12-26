# DEVAPI2 — Fresh API Foundation

DEVAPI2 is an independent ASP.NET Core API foundation, not a copy of legacy DevApi.

## Projects
- RestaurantManagement.API: HTTP endpoints and composition root.
- RestaurantManagement.Application: shared API configuration, use cases and persistence contracts.
- RestaurantManagement.Domain: domain entities and rules.
- RestaurantManagement.Infrastructure: SQL Server repositories and Unit of Work.

## Architecture rules
1. Controllers remain thin; no SQL or business workflows in controllers.
2. Application owns use-case orchestration and repository contracts.
3. Infrastructure implements repositories and SQL persistence.
4. Multi-record writes use one scoped Unit of Work transaction; rollback on failure.
5. Keep API route templates, configuration keys and defaults in `ApiConfiguration`.
6. Keep credentials out of source control. Use User Secrets locally and environment variables when hosted.
7. Keep UI and API in separate branches and projects.

## Offline-first synchronization foundation
- The MAUI client owns local-first operations in SQLite and its Outbox.
- When connectivity returns, the client pushes pending operations to `POST /api/sync/push`.
- The API validates a batch (1–100 operations), stores it in SQL Server `dbo.SyncInbox`, and returns per-operation acknowledgements.
- A unique key on `(DeviceId, OperationId)` makes retries idempotent. The client can safely retry after network failures.
- Apply `Database/DEVAPI2/001_SyncInbox.sql` to the target SQL Server database before using the sync endpoint.
- This inbox is the transport/persistence foundation. Module-specific handlers that validate and apply POS, Orders, KOT, Menu and other business operations are subsequent implementation work.

## Current endpoints
- `GET /health` and `GET /api/health`
- `POST /api/auth/login` (bootstrap credentials supplied through environment/User Secrets)
- `GET /api/dashboard/summary` (authenticated Phase 1 placeholder response)
- `POST /api/sync/push` (authenticated, idempotent sync inbox)

## Configuration
Supply these values outside source control:
- `ConnectionStrings__DefaultConnection`
- `Authentication__BootstrapEmail`
- `Authentication__BootstrapPassword`
- `Authentication__JwtSigningKey` (at least 32 bytes; keep stable across restarts)
- Optional `Authentication__Issuer` and `Authentication__Audience`

## Build
`dotnet restore RestaurantManagement.API/RestaurantManagement.API.csproj`

`dotnet build RestaurantManagement.API/RestaurantManagement.API.csproj -c Release`
