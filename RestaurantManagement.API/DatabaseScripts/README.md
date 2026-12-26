# SwapDigitClone database scripts

The central database name is **SwapDigitClone**. All SQL scripts for this API live in this folder.

## Manual SQL Server execution

Open SQL Server Management Studio (SSMS), connect to your local SQL Server instance, then run the schema files in this order:

1. `001_CreateDatabaseAndOwnerSchema.sql` — creates `SwapDigitClone` and `dbo.OwnerAccounts`.
2. `002_OwnerIndexes.sql` — creates separate unique email and mobile indexes.
3. `003_OwnerStoredProcedures.sql` — creates owner registration, lookup and password-update procedures.
4. `004_SyncInbox.sql` — creates the durable sync inbox and idempotency constraint.
5. `006_OwnerProfileImage.sql` — retained as a no-op migration placeholder; profile images are not in scope.
6. `007_OwnerProfileImageProcedures.sql` — defines owner profile lookup procedures without image storage.
7. `008_SyncInboxOperation.sql` — adds the operation name to inbox records (required by the current API code).
8. `009_PosBusinessTables.sql` — adds owner-scoped POS orders, bills, order items, payments and KOT tables; adds OwnerId to sync inbox records.
9. `010_KotStatusSync.sql` — adds the timestamp used for last-write-wins KOT status updates.

After the schema scripts, use `005_AuthApiVerification.http` for optional API smoke tests.

For each SQL file: open it in SSMS, confirm the server connection, press **Execute (F5)**, and verify the Messages pane reports success. Stop if any script reports an error. Do not run later scripts until the failed script has been corrected and rerun.

## Configure and run the API locally (PowerShell)

Run from the repository root. Replace the server/instance in the connection string if your SQL Server is not the local default instance.

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=SwapDigitClone;Trusted_Connection=True;TrustServerCertificate=True;"
$env:Authentication__JwtSigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet run --project .\RestaurantManagement.API\RestaurantManagement.API.csproj --urls http://localhost:5078
```

Keep the API terminal open while testing. Generate a fresh signing key only for a new local environment; changing it invalidates previously issued access tokens. Never commit connection strings containing passwords or JWT signing keys.

## Manual API tests

Open `005_AuthApiVerification.http` in Visual Studio / VS Code REST Client and run:

1. Health check.
2. Owner registration (once per unique email/mobile).
3. Login with email.
4. Login with mobile.
5. Profile and password change using the returned access token.

Password change is authenticated and requires the current password as well as the email/mobile identifier, new password and confirmation.

## Sync scope

The push endpoint validates authenticated owner-scoped batches and stores each unique operation in `dbo.SyncInbox`. `PosOrder/CreateOrder` is now applied transactionally to `dbo.PosOrders`, `dbo.PosBills`, `dbo.PosOrderItems`, `dbo.PosPayments` and `dbo.PosKotTickets`; retries are deduplicated using `(DeviceId, OperationId)`. Incremental pull is available by owner-scoped `SyncInboxId` cursor, and the MAUI client applies pulled `PosOrder/CreateOrder` aggregates idempotently to SQLite. The current POS operation is append-only; KOT status updates (`Pending` → `Preparing` → `Ready` → `Served`) sync with timestamp-based last-write-wins handling. Order edit/cancel conflict resolution, bill/invoice numbering rules, menu master-data sync and payment-gateway confirmation remain outside this slice. A locally recorded Cash payment is marked recorded; non-cash methods remain Pending and are not treated as gateway-confirmed.
