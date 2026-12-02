/*
    swapDigit subscription plans - additive, schema-aligned setup
    Database: swapDigitDb
    Run this script in SSMS after the main FreshSetup table script.

    Safe to re-run:
      - Does not drop/recreate tables.
      - Does not delete subscriptions or audit history.
      - Updates plan catalogue values by PlanCode and inserts only missing plans.
*/
USE [swapDigitDb];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.SubscriptionPlans', N'U') IS NULL
    THROW 51000, 'dbo.SubscriptionPlans is missing. Run the main database table setup first.', 1;
IF OBJECT_ID(N'dbo.Subscriptions', N'U') IS NULL
    THROW 51001, 'dbo.Subscriptions is missing. Run the main database table setup first.', 1;
IF OBJECT_ID(N'dbo.SubscriptionAudit', N'U') IS NULL
    THROW 51002, 'dbo.SubscriptionAudit is missing. Run the main database table setup first.', 1;
GO

/* Fail clearly if this is an older incompatible subscription schema. */
IF COL_LENGTH(N'dbo.SubscriptionPlans', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'PlanName') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'Description') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'TrialDays') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'FeaturesJson') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'IsActive') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'SortOrder') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'UpdatedDate') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'IsDeleted') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'StartsDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'EndDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'CreatedDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'UpdatedBy') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'UpdatedDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'IsDeleted') IS NULL
    THROW 51003, 'Subscription schema is not the current INT-based swapDigit schema. Do not run a destructive reset; review the installed schema before proceeding.', 1;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Free Trial',
           Description = N'7-day free trial automatically assigned when an owner registers.',
           MonthlyPrice = 0, QuarterlyPrice = 0, YearlyPrice = 0,
           TrialDays = 7,
           FeaturesJson = N'["POS Billing","Orders","Tables","Menu Management","Basic Reports","Trial Access"]',
           IsActive = 1, SortOrder = 0, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'FREE';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'FREE', N'Free Trial', N'7-day free trial automatically assigned when an owner registers.',
             0, 0, 0, 7,
             N'["POS Billing","Orders","Tables","Menu Management","Basic Reports","Trial Access"]',
             1, 0, SYSUTCDATETIME(), 0);

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Basic',
           Description = N'Essential tools for a small restaurant.',
           MonthlyPrice = 499, QuarterlyPrice = 1299, YearlyPrice = 4999,
           TrialDays = 0,
           FeaturesJson = N'["POS Billing","Orders","Tables","Menu Management","Basic Reports"]',
           IsActive = 1, SortOrder = 1, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'BASIC';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'BASIC', N'Basic', N'Essential tools for a small restaurant.',
             499, 1299, 4999, 0,
             N'["POS Billing","Orders","Tables","Menu Management","Basic Reports"]',
             1, 1, SYSUTCDATETIME(), 0);

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Professional',
           Description = N'Advanced restaurant operations with inventory and kitchen workflows.',
           MonthlyPrice = 999, QuarterlyPrice = 2699, YearlyPrice = 9999,
           TrialDays = 0,
           FeaturesJson = N'["Everything in Basic","Inventory & Stock","Reservations","KOT","Advanced Reports"]',
           IsActive = 1, SortOrder = 2, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'PRO';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'PRO', N'Professional', N'Advanced restaurant operations with inventory and kitchen workflows.',
             999, 2699, 9999, 0,
             N'["Everything in Basic","Inventory & Stock","Reservations","KOT","Advanced Reports"]',
             1, 2, SYSUTCDATETIME(), 0);

    UPDATE dbo.SubscriptionPlans
       SET PlanName = N'Business',
           Description = N'Complete restaurant operations for growing teams.',
           MonthlyPrice = 1999, QuarterlyPrice = 5399, YearlyPrice = 19999,
           TrialDays = 0,
           FeaturesJson = N'["Everything in Professional","Staff Management","Priority Support","Multi-user Access"]',
           IsActive = 1, SortOrder = 3, UpdatedDate = SYSUTCDATETIME(),
           IsDeleted = 0
     WHERE PlanCode = N'BUSINESS';

    IF @@ROWCOUNT = 0
        INSERT dbo.SubscriptionPlans
            (PlanCode, PlanName, Description, MonthlyPrice, QuarterlyPrice, YearlyPrice,
             TrialDays, FeaturesJson, IsActive, SortOrder, CreatedDate, IsDeleted)
        VALUES
            (N'BUSINESS', N'Business', N'Complete restaurant operations for growing teams.',
             1999, 5399, 19999, 0,
             N'["Everything in Professional","Staff Management","Priority Support","Multi-user Access"]',
             1, 3, SYSUTCDATETIME(), 0);

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Subscriptions')
          AND name = N'IX_Subscriptions_Restaurant_CreatedDate'
    )
        CREATE INDEX IX_Subscriptions_Restaurant_CreatedDate
            ON dbo.Subscriptions(RestaurantId, CreatedDate DESC)
            INCLUDE(SubscriptionPlanId, Status, EndDate, BillingCycle, Amount)
            WHERE IsDeleted = 0;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.SubscriptionAudit')
          AND name = N'IX_SubscriptionAudit_Restaurant_ActionDate'
    )
        CREATE INDEX IX_SubscriptionAudit_Restaurant_ActionDate
            ON dbo.SubscriptionAudit(RestaurantId, ActionDate DESC)
            INCLUDE(SubscriptionId, ActionType)
            WHERE IsDeleted = 0;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

SELECT SubscriptionPlanId, PlanCode, PlanName, MonthlyPrice, QuarterlyPrice,
       YearlyPrice, TrialDays, IsActive
FROM dbo.SubscriptionPlans
WHERE IsDeleted = 0
ORDER BY SortOrder, PlanName;
GO

PRINT 'Subscription plans are aligned with the INT-based schema. Existing subscriptions and audit records were preserved.';
GO
