/*
    swapDigit subscription details/history support
    Database: swapDigitDb
    Run after 02_Subscription_Activation.sql.

    This is an additive, re-runnable script:
      - Does not drop or recreate tables.
      - Does not delete or update subscription records.
      - Validates the columns used by the subscription history API.
      - Adds a filtered read index only when it is missing.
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

IF OBJECT_ID(N'dbo.Subscriptions', N'U') IS NULL
    THROW 51200, 'dbo.Subscriptions is missing. Run the existing database setup first.', 1;

IF OBJECT_ID(N'dbo.SubscriptionPlans', N'U') IS NULL
    THROW 51201, 'dbo.SubscriptionPlans is missing. Run 02_Subscription_Activation.sql first.', 1;
GO

IF COL_LENGTH(N'dbo.Subscriptions', N'SubscriptionId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'RestaurantId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'BillingCycle') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'Amount') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'StartsDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'EndDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'Status') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'CreatedDate') IS NULL
   OR COL_LENGTH(N'dbo.Subscriptions', N'IsDeleted') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'SubscriptionPlanId') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'PlanCode') IS NULL
   OR COL_LENGTH(N'dbo.SubscriptionPlans', N'PlanName') IS NULL
    THROW 51202, 'The installed subscription schema does not match the API history query. No data was changed.', 1;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Subscriptions')
      AND name = N'IX_Subscriptions_Restaurant_History'
)
BEGIN
    CREATE INDEX IX_Subscriptions_Restaurant_History
        ON dbo.Subscriptions(RestaurantId, CreatedDate DESC, SubscriptionId DESC)
        INCLUDE(SubscriptionPlanId, BillingCycle, Amount, StartsDate, EndDate, Status)
        WHERE IsDeleted = 0;
END;
GO

/* Verification: this should return the latest subscription rows for each restaurant. */
SELECT TOP (50)
    s.SubscriptionId,
    s.RestaurantId,
    sp.PlanCode,
    sp.PlanName,
    s.BillingCycle,
    s.Amount,
    s.StartsDate,
    s.EndDate,
    s.Status,
    s.CreatedDate
FROM dbo.Subscriptions AS s
INNER JOIN dbo.SubscriptionPlans AS sp
    ON sp.SubscriptionPlanId = s.SubscriptionPlanId
WHERE s.IsDeleted = 0
ORDER BY s.RestaurantId, s.CreatedDate DESC, s.SubscriptionId DESC;
GO

SELECT
    N'IX_Subscriptions_Restaurant_History' AS IndexName,
    CASE WHEN EXISTS
    (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Subscriptions')
          AND name = N'IX_Subscriptions_Restaurant_History'
    ) THEN N'ENABLED' ELSE N'MISSING' END AS IndexStatus;
GO
