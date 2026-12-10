using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles = "Owner,Manager"), Route("api/v1")]
public sealed class SettingsController(SqlDataAccess db) : ApiControllerBase(db)
{

    [HttpGet("settings/account")]
    public async Task<IActionResult> GetAccountSettings()
    {
        if(CurrentRestaurantId<=0)return BadRequest(new {success=false,message="Select a restaurant first."});
        var restaurant=await Db.QueryAsync("""
            SELECT RestaurantId,RestaurantName,Email,PhoneNumber,AddressLine1,City,State,PostalCode,Country,TimeZoneId
            FROM dbo.Restaurants WHERE RestaurantId=@RestaurantId AND IsDeleted=0
            """,P("@RestaurantId",CurrentRestaurantId));
        if(restaurant.Count==0)return NotFound();
        var preferences=await Db.QueryAsync("""
            SELECT SettingKey,SettingValue FROM dbo.RestaurantSettings
            WHERE RestaurantId=@RestaurantId AND IsDeleted=0 ORDER BY SettingKey
            """,P("@RestaurantId",CurrentRestaurantId));
        return Success(new {restaurant=restaurant[0],preferences});
    }

    [HttpPut("settings/account/restaurant"),Authorize(Roles="Owner")]
    public async Task<IActionResult> UpdateAccountRestaurant([FromBody]UpdateRestaurantAccountRequest r)
    {
        if(CurrentRestaurantId<=0)return BadRequest(new {success=false,message="Select a restaurant first."});
        if(string.IsNullOrWhiteSpace(r.RestaurantName)||r.RestaurantName.Trim().Length>180||
           (r.Email?.Length>256)||(r.PhoneNumber?.Length>25)||(r.AddressLine1?.Length>250)||
           (r.City?.Length>100)||(r.State?.Length>100)||(r.PostalCode?.Length>20)||(r.Country?.Length>100)||
           (r.TimeZoneId?.Length>100)||(!string.IsNullOrWhiteSpace(r.Email)&&!System.Net.Mail.MailAddress.TryCreate(r.Email,out _)))
            return BadRequest(new {success=false,message="Please check the restaurant details."});
        var count=await Db.ExecuteAsync("""
            UPDATE dbo.Restaurants SET RestaurantName=@Name,Email=@Email,PhoneNumber=@Phone,AddressLine1=@Address,
              City=@City,State=@State,PostalCode=@Postal,Country=@Country,TimeZoneId=@Zone,
              UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
            WHERE RestaurantId=@RestaurantId AND IsDeleted=0
            """,P("@Name",r.RestaurantName.Trim()),P("@Email",r.Email?.Trim()),P("@Phone",r.PhoneNumber?.Trim()),
            P("@Address",r.AddressLine1?.Trim()),P("@City",r.City?.Trim()),P("@State",r.State?.Trim()),
            P("@Postal",r.PostalCode?.Trim()),P("@Country",r.Country?.Trim()),P("@Zone",r.TimeZoneId?.Trim()),
            P("@UserId",CurrentUserId),P("@RestaurantId",CurrentRestaurantId));
        return count==0?NotFound():Success(null,"Restaurant profile saved.");
    }

    [HttpPut("settings/account/preferences")]
    public async Task<IActionResult> SaveAccountPreferences([FromBody]AccountPreferencesRequest r)
    {
        if(CurrentRestaurantId<=0)return BadRequest(new {success=false,message="Select a restaurant first."});
        var currency=r.Currency?.Trim().ToUpperInvariant();var zone=r.TimeZoneId?.Trim();
        if(string.IsNullOrWhiteSpace(currency)||currency.Length!=3||string.IsNullOrWhiteSpace(zone)||zone.Length>100)
            return BadRequest(new {success=false,message="Enter a valid currency code and time zone."});
        var json=System.Text.Json.JsonSerializer.Serialize(new {currency,timeZoneId=zone,emailNotifications=r.EmailNotifications,orderAlerts=r.OrderAlerts});
        await Db.ExecuteAsync("""
            IF EXISTS(SELECT 1 FROM dbo.RestaurantSettings WHERE RestaurantId=@RestaurantId AND SettingKey=N'AccountPreferences')
              UPDATE dbo.RestaurantSettings SET SettingValue=@Value,IsDeleted=0,DeletedBy=NULL,DeletedDate=NULL,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
              WHERE RestaurantId=@RestaurantId AND SettingKey=N'AccountPreferences';
            ELSE INSERT dbo.RestaurantSettings(RestaurantId,SettingKey,SettingValue,CreatedBy,CreatedDate,IsDeleted)
              VALUES(@RestaurantId,N'AccountPreferences',@Value,@UserId,SYSUTCDATETIME(),0);
            """,P("@RestaurantId",CurrentRestaurantId),P("@Value",json),P("@UserId",CurrentUserId));
        return Success(null,"Business preferences saved.");
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings() =>
        Success(await Db.QueryAsync("SELECT SettingKey,SettingValue,UpdatedDate FROM dbo.RestaurantSettings WHERE RestaurantId=@RestaurantId AND IsDeleted=0 ORDER BY SettingKey",P("@RestaurantId",CurrentRestaurantId)));

    [HttpGet("settings/{key}")]
    public async Task<IActionResult> GetSetting(string key)
    {
        var rows = await Db.QueryAsync(
            "SELECT SettingKey,SettingValue,UpdatedDate FROM dbo.RestaurantSettings WHERE RestaurantId=@RestaurantId AND SettingKey=@Key AND IsDeleted=0",
            P("@RestaurantId",CurrentRestaurantId),P("@Key",key));
        return rows.Count == 0 ? NotFound() : Success(rows[0]);
    }

    [HttpPut("settings/{key}")]
    public async Task<IActionResult> SetSetting(string key, [FromBody] SettingValue request)
    {
        if(CurrentRestaurantId<=0)return BadRequest(new {success=false,message="Select a restaurant first."});
        if (string.IsNullOrWhiteSpace(key) || key.Length > 120 || request.Value is null || request.Value.Length > 4000)
            return BadRequest(new { success = false, message = "Setting key and value are required; key max 100 and value max 4000 characters." });

        await Db.ExecuteAsync(
            "IF EXISTS(SELECT 1 FROM dbo.RestaurantSettings WHERE RestaurantId=@RestaurantId AND SettingKey=@Key) " +
            "UPDATE dbo.RestaurantSettings SET SettingValue=@Value,IsDeleted=0,DeletedBy=NULL,DeletedDate=NULL,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RestaurantId=@RestaurantId AND SettingKey=@Key " +
            "ELSE INSERT dbo.RestaurantSettings(RestaurantId,SettingKey,SettingValue,CreatedBy,CreatedDate,IsDeleted) VALUES(@RestaurantId,@Key,@Value,@UserId,SYSUTCDATETIME(),0)",
            P("@RestaurantId",CurrentRestaurantId),P("@UserId",CurrentUserId),P("@Key",key.Trim()),P("@Value",request.Value));
        return Success(null, "Setting saved.");
    }

    [HttpGet("settings/subscriptions/current")]
    [HttpGet("subscriptions/current")]
    public async Task<IActionResult> CurrentSubscription()
    {
        if (CurrentRestaurantId <= 0 || CurrentUserId <= 0)
            return BadRequest(new { success = false, message = "Sign in and select a restaurant first." });

        var rows = await Db.QueryAsync(
            """
            SELECT TOP (1)
                s.SubscriptionId,
                s.RestaurantId,
                sp.PlanCode,
                sp.PlanName,
                sp.Description AS PlanDescription,
                s.BillingCycle,
                s.Amount,
                s.StartsDate,
                s.EndDate,
                s.Status,
                s.CreatedDate
            FROM dbo.Subscriptions AS s
            INNER JOIN dbo.SubscriptionPlans AS sp
                ON sp.SubscriptionPlanId = s.SubscriptionPlanId
            WHERE s.RestaurantId = @RestaurantId
              AND s.IsDeleted = 0
            ORDER BY s.CreatedDate DESC, s.SubscriptionId DESC
            """,
            P("@RestaurantId", CurrentRestaurantId));

        return Success(rows.FirstOrDefault());
    }

    [HttpGet("settings/subscriptions/history")]
    [HttpGet("subscriptions/history")]
    public async Task<IActionResult> SubscriptionHistory()
    {
        if (CurrentRestaurantId <= 0 || CurrentUserId <= 0)
            return BadRequest(new { success = false, message = "Sign in and select a restaurant first." });

        var rows = await Db.QueryAsync(
            """
            SELECT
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
            WHERE s.RestaurantId = @RestaurantId
              AND s.IsDeleted = 0
            ORDER BY s.CreatedDate DESC, s.SubscriptionId DESC
            """,
            P("@RestaurantId", CurrentRestaurantId));

        return Success(rows, "Subscription history loaded successfully.");
    }

    [HttpGet("settings/subscriptions/plans")]
    [HttpGet("subscriptions/plans")]
    [AllowAnonymous]
    public async Task<IActionResult> Plans()
    {
        var plans = await Db.QueryAsync(
            """
            SELECT
                SubscriptionPlanId,
                PlanCode,
                PlanName,
                Description,
                MonthlyPrice,
                QuarterlyPrice,
                YearlyPrice,
                TrialDays,
                FeaturesJson
            FROM dbo.SubscriptionPlans
            WHERE IsActive = 1 AND IsDeleted = 0
            ORDER BY SortOrder, PlanName
            """);

        return Success(plans, "Subscription plans loaded successfully.");
    }

    // Payment gateway integration is a separate phase. This endpoint records an
    // owner-selected plan against the selected restaurant and writes audit rows.
    [HttpPost("settings/subscriptions/request"), Authorize(Roles = "Owner")]
    [HttpPost("subscriptions/request"), Authorize(Roles = "Owner")]
    public async Task<IActionResult> RequestSubscription([FromBody] SubscriptionRequest request)
    {
        if (CurrentRestaurantId <= 0 || CurrentUserId <= 0)
            return BadRequest(new { success = false, message = "Sign in and select a restaurant first." });

        var planCode = request.PlanCode?.Trim().ToUpperInvariant();
        var cycle = request.BillingCycle?.Trim();
        if (string.IsNullOrWhiteSpace(planCode))
            return BadRequest(new { success = false, message = "Select a subscription plan." });
        if (cycle is not ("Monthly" or "Quarterly" or "Yearly"))
            return BadRequest(new { success = false, message = "Billing cycle must be Monthly, Quarterly or Yearly." });
        if (planCode == "FREE")
            return BadRequest(new { success = false, message = "The free trial is assigned automatically when the owner account is created." });

        var plans = await Db.QueryAsync(
            """
            SELECT TOP (1)
                SubscriptionPlanId, PlanCode, PlanName,
                MonthlyPrice, QuarterlyPrice, YearlyPrice
            FROM dbo.SubscriptionPlans
            WHERE PlanCode = @PlanCode AND IsActive = 1 AND IsDeleted = 0
            """,
            P("@PlanCode", planCode));

        if (plans.Count == 0)
            return BadRequest(new { success = false, message = "Selected subscription plan is not available." });

        var plan = plans[0];
        var amount = Convert.ToDecimal(cycle == "Monthly"
            ? plan["MonthlyPrice"]
            : cycle == "Quarterly" ? plan["QuarterlyPrice"] : plan["YearlyPrice"]);
        var months = cycle == "Monthly" ? 1 : cycle == "Quarterly" ? 3 : 12;

        var created = await Db.QueryAsync(
            """
            SET XACT_ABORT ON;
            BEGIN TRY
                BEGIN TRANSACTION;

                DECLARE @Changed TABLE
                (
                    SubscriptionId INT NOT NULL,
                    SubscriptionPlanId INT NOT NULL,
                    Status NVARCHAR(30) NOT NULL,
                    EndDate DATETIME2(0) NOT NULL
                );

                UPDATE dbo.Subscriptions
                SET Status = N'Expired',
                    UpdatedBy = @UserId,
                    UpdatedDate = SYSUTCDATETIME()
                OUTPUT
                    inserted.SubscriptionId,
                    inserted.SubscriptionPlanId,
                    deleted.Status,
                    deleted.EndDate
                INTO @Changed(SubscriptionId, SubscriptionPlanId, Status, EndDate)
                WHERE RestaurantId = @RestaurantId
                  AND IsDeleted = 0
                  AND Status IN (N'Active', N'Trial');

                INSERT dbo.SubscriptionAudit
                (
                    SubscriptionId, RestaurantId, ActionType,
                    OldValuesJson, NewValuesJson, ActionDate,
                    CreatedBy, CreatedDate, IsDeleted
                )
                SELECT
                    c.SubscriptionId,
                    @RestaurantId,
                    N'Replaced',
                    (SELECT c.SubscriptionPlanId AS subscriptionPlanId,
                            c.Status AS status, c.EndDate AS endDate
                     FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                    (SELECT N'Expired' AS status FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                    SYSUTCDATETIME(), @UserId, SYSUTCDATETIME(), 0
                FROM @Changed AS c;

                DECLARE @NewSubscription TABLE (SubscriptionId INT NOT NULL);

                INSERT dbo.Subscriptions
                (
                    RestaurantId, SubscriptionPlanId, StartsDate, EndDate,
                    Status, BillingCycle, Amount, AutoRenew,
                    CreatedBy, CreatedDate, IsDeleted
                )
                OUTPUT inserted.SubscriptionId INTO @NewSubscription(SubscriptionId)
                VALUES
                (
                    @RestaurantId, @SubscriptionPlanId, SYSUTCDATETIME(),
                    DATEADD(MONTH, @Months, SYSUTCDATETIME()),
                    N'Active', @BillingCycle, @Amount, 0,
                    @UserId, SYSUTCDATETIME(), 0
                );

                DECLARE @SubscriptionId INT = (SELECT TOP (1) SubscriptionId FROM @NewSubscription);

                INSERT dbo.SubscriptionAudit
                (
                    SubscriptionId, RestaurantId, ActionType,
                    OldValuesJson, NewValuesJson, ActionDate,
                    CreatedBy, CreatedDate, IsDeleted
                )
                VALUES
                (
                    @SubscriptionId, @RestaurantId, N'Activated', NULL,
                    (SELECT @SubscriptionPlanId AS subscriptionPlanId,
                            @PlanCode AS planCode, @BillingCycle AS billingCycle,
                            @Amount AS amount, N'Active' AS status
                     FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                    SYSUTCDATETIME(), @UserId, SYSUTCDATETIME(), 0
                );

                COMMIT TRANSACTION;

                SELECT @SubscriptionId AS SubscriptionId;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH;
            """,
            P("@RestaurantId", CurrentRestaurantId),
            P("@UserId", CurrentUserId),
            P("@SubscriptionPlanId", plan["SubscriptionPlanId"]),
            P("@PlanCode", plan["PlanCode"]),
            P("@BillingCycle", cycle),
            P("@Amount", amount),
            P("@Months", months));

        var subscriptionId = Convert.ToInt32(created[0]["SubscriptionId"]);
        return CreatedResult(new
        {
            subscriptionId,
            userId = CurrentUserId,
            restaurantId = CurrentRestaurantId,
            planCode = plan["PlanCode"],
            planName = plan["PlanName"],
            billingCycle = cycle,
            amount,
            status = "Active"
        }, "Subscription activated and saved successfully.");
    }

}

public sealed record SettingValue(string Value);
public sealed record SubscriptionRequest(string PlanCode, string BillingCycle);
