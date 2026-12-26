# SwapDigitClone database scripts

Run the scripts manually in SQL Server Management Studio (SSMS), connected to your target SQL Server instance. Execute each file in order and verify the Messages pane before continuing.

1. `001_CreateDatabaseAndOwnerSchema.sql` — creates database `SwapDigitClone` and `dbo.OwnerAccounts`.
2. `002_OwnerIndexes.sql` — creates unique email/mobile indexes and a lookup index.
3. `003_OwnerStoredProcedures.sql` — creates owner registration, lookup and password-update procedures.
4. `004_SyncInbox.sql` — creates the offline-to-online sync inbox.

For each script: open the file in SSMS, confirm the SQL Server connection, press Execute (F5), and verify that the Messages pane reports success. Stop if a script reports an error; do not continue to the next script.

The API reads its SQL connection string and JWT signing key from User Secrets or environment variables. Never commit real credentials or signing keys to Git.
