# DEVAPI2 — Phase 1 API foundation

## Branch baseline

DEVAPI2 is created from the existing DevApi branch so current API endpoints, database scripts, authentication and deployment workflow are preserved. DEVAPI2 is the isolated API development branch; DEVUI2 remains the MAUI UI branch.

## Current request flow

Controller -> Application Service -> Module Repository -> ISqlRepository -> SqlDataAccess -> SQL Server.

- Controllers own HTTP binding, authorization and response mapping only.
- Services own validation, business rules and use-case orchestration.
- Module repository interfaces and implementations own module SQL.
- ISqlRepository is the low-level parameterized SQL execution abstraction.
- SqlDataAccess owns connection lifetime, command execution and tenant/user session context.
- IUnitOfWork / SqlUnitOfWork provide an ambient transaction boundary for multi-repository application use cases. Keep SQL operations sequential inside the scope; avoid parallel SQL commands.

## Phase 1 scope

- Preserve current API routes and request/response contracts.
- Keep tenant scoping and SQL session context intact.
- Register repositories, services and Unit of Work through dependency injection.
- Keep parameterized SQL only.
- Retain global exception handling, Serilog request logging, JWT authorization and rate limiting.
- Keep SQL connection strings, JWT signing keys and other secrets outside committed configuration; supply them through user-secrets or deployment environment variables.

## Existing module migration status

Catalog and Floor/Table already follow Controller -> Service -> Repository.
Reports, Notifications and Inventory also have repository/service abstractions in the current branch. Auth retains its existing business-logic/data-access separation.
POS/Billing, Orders, KOT, Reservations, Restaurants, Roles, Settings/Subscriptions, Support and Users still require review and migration where controller or business logic responsibilities are mixed.

## API contract

- Health: GET /health
- API base path: /api/v1
- Success envelope: { "success": true, "message": "Success", "data": ... }
- Error envelope: { "success": false, "message": "...", "traceId": "..." }
- Authentication: Bearer JWT for protected routes.
- Tenant context: restaurant_id claim; user context: NameIdentifier/sub claim.

## Verification policy

A push is not a build verification. Run dotnet restore/build and API integration tests in CI. Test health, authorization, validation, not-found/conflict, and tenant isolation. Do not mark Phase 1 complete until CI reports success and SQL-dependent tests run against a configured test database.
