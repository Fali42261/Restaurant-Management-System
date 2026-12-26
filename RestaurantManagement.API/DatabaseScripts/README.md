# SwapDigitClone database scripts

The central database name is **SwapDigitClone**. All SQL scripts for this API live in this folder.

## Manual SQL Server execution

Open SQL Server Management Studio (SSMS), connect to your local SQL Server instance, then run the files in this exact order:

1. `001_CreateDatabaseAndOwnerSchema.sql` — creates `SwapDigitClone` and `dbo.OwnerAccounts`.
2. `002_OwnerIndexes.sql` — creates unique email/mobile indexes and a lookup index.
3. `003_OwnerStoredProcedures.sql` — creates owner registration, lookup and password-update procedures.
4. `004_SyncInbox.sql` — creates the offline-to-online sync inbox.\n5. `006_OwnerProfileImage.sql` — adds optional binary profile-image storage to owner accounts.\n6. `007_OwnerProfileImageProcedures.sql` — adds the image update procedure and updates owner profile reads to include the saved image.\n7. `005_AuthApiVerification.http` — optional API smoke-test requests (run after the schema scripts).

For each file: open it in SSMS, confirm the server connection, press **Execute (F5)**, and verify the Messages pane reports success. Stop if any script reports an error. Do not run later scripts until the failed script has been corrected and rerun.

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
5. Profile, password change, then logout using the access token returned by login.

Password change is authenticated and requires the current password as well as the email/mobile identifier, new password and confirmation. This prevents another person from resetting an account merely by knowing its email or mobile number.
