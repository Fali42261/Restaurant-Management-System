# DatabaseScript01 — swapDigitDb complete database scripts

**Repository branch:** `DevApi`  
**Folder:** `RestaurantManagement.API/Database/DatabaseScript01/`  
**Target database:** `swapDigitDb`  
**Schema contract:** SQL Server with INT identity keys (`Users.UserId`, `Roles.RoleId`, etc.).

## Files

1. **`00_Preflight_Audit.sql`** — read-only snapshot of the existing database: tables/columns, keys, foreign keys, indexes, stored-procedure parameters and duplicate-data blockers.
2. **`01_DatabaseScript01.sql`** — the consolidated installer/alignment script. It contains the current schema in dependency order: tables, columns, PK/FK constraints, unique constraints, indexes, reference/permission seed rows, stored procedures, notification tables and triggers.
3. **`02_Verify_DatabaseScript01.sql`** — read-only verification of the expected tables, stored procedures, indexes and triggers. It reports `MISSING` or `DISABLED` objects.

## Current object inventory

- **33 tables** (including `Roles`, `Permissions`, `RolePermissions`, POS/KOT, reservations, inventory, support, audit and SQL-backed notifications).
- **37 stored procedures** for Auth, dashboard/reports, reservations, restaurant membership, staff, KOT and inventory.
- **32 distinct named indexes** for uniqueness, tenant filtering and common lookups.
- **5 SQL triggers** for order, KOT, reservation, payment and low-stock in-app notification events.

## Floor & Table uniqueness fix

- Floor names and table names are unique per restaurant only while `IsDeleted=0`.
- Soft-deleted floor/table names can be reused, matching the API duplicate checks.
- The installer checks for existing active duplicates and stops with a clear error before creating the filtered unique indexes.
- The legacy `Database/Scripts/03_Floor_Table_Dynamic_Integration.txt` is now a read-only warning/inspection script. Do not use it as an installer.

## Recommended execution order

1. Take and verify a full backup of the SQL Server database.
2. Run `00_Preflight_Audit.sql` against the existing `swapDigitDb`; save the results.
3. Review the audit and resolve duplicate active email/mobile/restaurant records if reported.
4. Run **only** `01_DatabaseScript01.sql` in SSMS as one script.
5. Review every result set and error. Do not proceed if the script throws a schema compatibility or duplicate-data error.
6. Run `02_Verify_DatabaseScript01.sql` and confirm every expected object reports `OK`.
7. Only then continue with API integration/E2E tests.

## Safety and compatibility

- The installer creates `swapDigitDb` only when it does not exist.
- It creates missing tables and applies guarded schema/index/foreign-key changes; it does not drop/recreate existing tables or truncate business data.
- There is no executable `DROP DATABASE`, `DROP TABLE` or `TRUNCATE TABLE` statement in the consolidated installer.
- It reuses the existing `Roles`, `Permissions` and `RolePermissions` objects; it does not create duplicate versions.
- It expects the current INT schema. If the database still has the old GUID structure or incompatible columns, it stops; it does not perform an automatic GUID-to-INT migration.
- A tenant-aware role-index change removes the old `UQ_Roles_RoleName` constraint only when that exact constraint exists, then creates the filtered system/restaurant role indexes.
- Do not run the legacy `FreshSetup` scripts or old individual integration scripts as a second installation path. They are historical and can conflict with this consolidated installer. The old Floor/Table patch has been made read-only to prevent applying its incompatible GUID-era column names.
- A successful script run does not by itself prove every API endpoint or physical device workflow works; those require separate API, database and UI E2E testing.

