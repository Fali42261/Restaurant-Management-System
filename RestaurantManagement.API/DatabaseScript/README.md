# SwapDigit SQL Database Scripts

Run these scripts in SQL Server Management Studio (SSMS), one at a time, in this order. Check the Messages tab after each script. Stop if any error appears.

1. 001_CreateDatabaseAndOwnerSchema.sql
2. 002_OwnerIndexes.sql
3. 003_OwnerStoredProcedures.sql
4. 004_SyncInbox.sql
5. 006_OwnerProfileImage.sql
6. 007_OwnerProfileImageProcedures.sql
7. 008_SyncInboxOperation.sql
8. 009_PosBusinessTables.sql
9. 010_KotStatusSync.sql
10. 011_OwnerTokenVersionAndSessionRevocation.sql
11. 012_PersistentRefreshTokens.sql

Notes:
- 005_AuthApiVerification.http is an HTTP API verification file, not SQL; do not run it in SSMS.
- Script 012 creates the hashed refresh-token table and rotation procedures. The API must not be tested for persistent sign-in until script 012 has been executed successfully.
- 006_OwnerProfileImage.sql is a no-op placeholder and makes no database changes.
- Confirm the target database name before execution. Do not drop or delete an existing database to rerun scripts.
- If the database already contains data, take a backup first.
