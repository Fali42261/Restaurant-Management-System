# swapDigit Database Setup

## Approved script

Run only:

- [00_Complete_INT_Database_Alignment.sql](00_Complete_INT_Database_Alignment.sql)

Target database: `swapDigitDb`  
Target schema: SQL Server INT IDENTITY keys.

## Before execution

1. Take and verify a full SQL Server backup.
2. Open SSMS and connect to the SQL Server instance that hosts the existing `swapDigitDb`.
3. Open the approved script and execute it as a single script.
4. Review all result sets and any SQL errors before testing the API.

## Safety and behavior

- The approved script creates `swapDigitDb` only if it does not exist.
- It creates missing base tables but does not drop or recreate existing tables.
- It preserves existing business records.
- It uses guarded index/foreign-key creation and `CREATE OR ALTER PROCEDURE`.
- It installs the current INT schema procedure contracts for authentication, restaurant membership, subscriptions, dashboard/reports, reservations, staff, KOT and inventory.
- It adds the restaurant operating-hours fields required by the current restaurant API.
- It seeds missing system reference rows and permission catalog entries without using `MERGE` or overwriting tenant custom roles.
- It stops when the existing schema does not match the expected INT contract. It does not attempt an automatic GUID-to-INT conversion.

## Do not run legacy scripts

Do not execute these old setup/integration files as part of the current installation:

- `FreshSetup/01_Fresh_Database_Tables.txt`
- `FreshSetup/02_Fresh_Database_Tables.txt` (legacy destructive bootstrap; drops/recreates the database)
- `FreshSetup/03_Fresh_Database_Procedures.txt` separately
- `Scripts/01_Tables_And_Seed_Data.txt`
- `Scripts/03_Floor_Table_Dynamic_Integration.txt`
- `Scripts/04_Store_Godown_Inventory_Integration.txt`
- `Scripts/04_Table_Order_KOT_Billing_Workflow.sql`
- `FreshSetup/04_Menu_Management_Catalog_Validation.sql`
- `Scripts/02_Subscription_Activation.sql`
- `Scripts/03_Subscription_History_Read_Model.sql`
- `Scripts/04_Auth_Unique_Email_Mobile_Indexes.sql`
- `Scripts/05_RestaurantName_Unique_Index.sql`
- `Scripts/05_KOT_Dynamic_Integration.sql`
- `Scripts/06_Staff_Management.sql`
- `Scripts/07_Settings_Roles_Support_Integration.sql`
- `Scripts/08_Inventory_Int_Schema_Alignment.sql`

Those files are retained for historical reference and are not the approved execution path. The approved consolidated script contains the current compatible procedure definitions and INT schema alignment.

## Verification

The script returns the installed tables, procedures and indexes at the end. The repository's `DevApi SQL and Auth Integration` workflow runs this same approved script against a disposable SQL Server container and then performs API smoke tests.

A successful GitHub workflow validates the disposable CI database only. It does not prove that a user's existing SQL Server instance has been migrated; the approved script must still be run and reviewed on that instance.


## In-app notifications

The consolidated installer also creates `Notifications` and `NotificationReads` (per-user read state), plus database event triggers for new orders, KOT creation/status changes, reservations, completed payments, and low-stock movements. The authenticated API is available under `/api/v1/notifications`:

- `GET /api/v1/notifications?pageSize=50` — latest notifications and unread count for the signed-in restaurant/user.
- `PUT /api/v1/notifications/{id}/read` — mark one notification as read.
- `PUT /api/v1/notifications/read-all` — mark all current restaurant notifications as read.

The MAUI dashboard refreshes the bell list periodically while the page is open. This is in-app polling, not mobile push delivery; Firebase Cloud Messaging is a separate future phase.
