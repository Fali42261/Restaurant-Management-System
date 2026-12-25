using System.Data;
using Microsoft.Data.SqlClient;
using RestaurantManagement.API.Common.Constants;
using RestaurantManagement.API.Infrastructure;

namespace RestaurantManagement.API.Modules.Auth.DataAccess;

/// <summary>
/// Authentication database boundary. Fresh swapDigitDb uses INT IDENTITY user and restaurant keys.
/// </summary>
public sealed class AuthDataAccess(SqlDataAccess sqlDataAccess, ILogger<AuthDataAccess> logger)
{
    public async Task<AuthOwnerRegistrationDbResult> RegisterOwnerAsync(
        string fullName, string email, string mobileNumber, string passwordHash, string restaurantName,
        CancellationToken cancellationToken = default)
    {
        ValidateText(fullName, AuthConstants.FullNameMaxLength, nameof(fullName));
        ValidateText(email, AuthConstants.EmailMaxLength, nameof(email));
        ValidateText(mobileNumber, AuthConstants.MobileMaxLength, nameof(mobileNumber));
        ValidateText(passwordHash, AuthConstants.PasswordHashMaxLength, nameof(passwordHash));
        ValidateText(restaurantName, AuthConstants.RestaurantNameMaxLength, nameof(restaurantName));

        List<Dictionary<string, object?>> rows;
        try
        {
            rows = await Query("dbo.usp_Auth_RegisterOwner", cancellationToken,
                NVarCharParameter("@FullName", fullName, AuthConstants.FullNameMaxLength),
                NVarCharParameter("@Email", email, AuthConstants.EmailMaxLength),
                NVarCharParameter("@MobileNumber", mobileNumber, AuthConstants.MobileMaxLength),
                NVarCharParameter("@PasswordHash", passwordHash, AuthConstants.PasswordHashMaxLength),
                NVarCharParameter("@RestaurantName", restaurantName, AuthConstants.RestaurantNameMaxLength));
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            // The filtered unique indexes are the final concurrency-safe guard.
            // Return a conflict response rather than an unhandled HTTP 500.
            var duplicateMessage = ex.Message.Contains("UX_Restaurants_Name_Active", StringComparison.OrdinalIgnoreCase)
                ? "This restaurant name is already registered. Please use a different name."
                : ex.Message.Contains("UX_Users_Mobile_Active", StringComparison.OrdinalIgnoreCase)
                    ? "This mobile number is already registered."
                    : "This email address is already registered.";
            return new AuthOwnerRegistrationDbResult(false, 0, 0, 0, duplicateMessage);
        }

        if (rows.Count == 0)
            throw new DataException("Owner registration procedure returned no result.");

        var row = rows[0];
        return new AuthOwnerRegistrationDbResult(
            ReadBoolean(row, "Success"),
            ReadInt32(row, "UserId"),
            ReadInt32(row, "RestaurantId"),
            ReadInt32(row, "SubscriptionId"),
            row.TryGetValue("Message", out var message) ? message?.ToString() ?? string.Empty : string.Empty);
    }

    public Task<List<Dictionary<string, object?>>> LoginUserAsync(string identifier, CancellationToken cancellationToken = default)
    {
        ValidateText(identifier, AuthConstants.EmailMaxLength, nameof(identifier));
        return Query("dbo.usp_Auth_LoginUser", cancellationToken,
            NVarCharParameter("@Identifier", identifier, AuthConstants.EmailMaxLength));
    }

    public Task<List<Dictionary<string, object?>>> GetRestaurantsAsync(int userId, CancellationToken cancellationToken = default) =>
        Query("dbo.usp_Auth_GetUserRestaurants", cancellationToken, IntParameter("@UserId", userId));

    public Task<int> CreateRefreshTokenAsync(int userId, string tokenHash, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        ValidateHash(tokenHash, nameof(tokenHash));
        return Execute("dbo.usp_Auth_CreateRefreshToken", cancellationToken,
            IntParameter("@UserId", userId),
            CharParameter("@TokenHash", tokenHash, AuthConstants.TokenHashLength),
            DateTimeParameter("@ExpiresAt", expiresAt));
    }

    public Task<List<Dictionary<string, object?>>> GetPasswordRecordAsync(int userId, CancellationToken cancellationToken = default) =>
        Query("dbo.usp_Auth_GetPasswordRecord", cancellationToken, IntParameter("@UserId", userId));

    public Task<List<Dictionary<string, object?>>> ChangePasswordAsync(int userId, string email, string passwordHash, CancellationToken cancellationToken = default)
    {
        ValidateText(email, AuthConstants.EmailMaxLength, nameof(email));
        ValidateText(passwordHash, AuthConstants.PasswordHashMaxLength, nameof(passwordHash));
        return Query("dbo.usp_Auth_ChangePassword", cancellationToken,
            IntParameter("@UserId", userId),
            NVarCharParameter("@Email", email, AuthConstants.EmailMaxLength),
            NVarCharParameter("@PasswordHash", passwordHash, AuthConstants.PasswordHashMaxLength));
    }

    public Task<List<Dictionary<string, object?>>> GetUserIdByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ValidateText(email, AuthConstants.EmailMaxLength, nameof(email));
        return Query("dbo.usp_Auth_GetUserIdByEmail", cancellationToken,
            NVarCharParameter("@Email", email, AuthConstants.EmailMaxLength));
    }

    public Task<List<Dictionary<string, object?>>> StartPasswordResetAsync(string email, string codeHash, CancellationToken cancellationToken = default)
    {
        ValidateText(email, AuthConstants.EmailMaxLength, nameof(email));
        ValidateHash(codeHash, nameof(codeHash));
        return Query("dbo.usp_Auth_StartPasswordReset", cancellationToken,
            NVarCharParameter("@Email", email, AuthConstants.EmailMaxLength),
            CharParameter("@CodeHash", codeHash, AuthConstants.TokenHashLength));
    }

    public Task<List<Dictionary<string, object?>>> ResetPasswordAsync(string email, string codeHash, string passwordHash, CancellationToken cancellationToken = default)
    {
        ValidateText(email, AuthConstants.EmailMaxLength, nameof(email));
        ValidateHash(codeHash, nameof(codeHash));
        ValidateText(passwordHash, AuthConstants.PasswordHashMaxLength, nameof(passwordHash));
        return Query("dbo.usp_Auth_ResetPassword", cancellationToken,
            NVarCharParameter("@Email", email, AuthConstants.EmailMaxLength),
            CharParameter("@CodeHash", codeHash, AuthConstants.TokenHashLength),
            NVarCharParameter("@PasswordHash", passwordHash, AuthConstants.PasswordHashMaxLength));
    }

    public Task<List<Dictionary<string, object?>>> RotateRefreshTokenAsync(string oldHash, string newHash, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        ValidateHash(oldHash, nameof(oldHash));
        ValidateHash(newHash, nameof(newHash));
        return Query("dbo.usp_Auth_RotateRefreshToken", cancellationToken,
            CharParameter("@OldTokenHash", oldHash, AuthConstants.TokenHashLength),
            CharParameter("@NewTokenHash", newHash, AuthConstants.TokenHashLength),
            DateTimeParameter("@ExpiresAt", expiresAt));
    }

    public Task<List<Dictionary<string, object?>>> GetMeAsync(int userId, CancellationToken cancellationToken = default) =>
        Query("dbo.usp_Auth_GetMe", cancellationToken, IntParameter("@UserId", userId));

    public Task<int> LogoutAsync(int userId, CancellationToken cancellationToken = default) =>
        Execute("dbo.usp_Auth_Logout", cancellationToken, IntParameter("@UserId", userId));

    private async Task<List<Dictionary<string, object?>>> Query(string procedure, CancellationToken cancellationToken, params SqlParameter[] parameters)
    {
        try { return await sqlDataAccess.QueryProcedureAsync(procedure, cancellationToken, parameters); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Auth database query failed. Procedure={Procedure}, SqlErrorNumber={SqlErrorNumber}", procedure, ex.Number);
            throw;
        }
        catch (Exception ex) { logger.LogError(ex, "Auth database query failed. Procedure={Procedure}", procedure); throw; }
    }

    private async Task<int> Execute(string procedure, CancellationToken cancellationToken, params SqlParameter[] parameters)
    {
        try { return await sqlDataAccess.ExecuteProcedureAsync(procedure, cancellationToken, parameters); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Auth database command failed. Procedure={Procedure}, SqlErrorNumber={SqlErrorNumber}", procedure, ex.Number);
            throw;
        }
        catch (Exception ex) { logger.LogError(ex, "Auth database command failed. Procedure={Procedure}", procedure); throw; }
    }

    private static bool ReadBoolean(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null && Convert.ToBoolean(value);

    private static int ReadInt32(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null ? Convert.ToInt32(value) : 0;

    private static void ValidateText(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        if (value.Length > maxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Value cannot exceed {maxLength} characters.");
    }

    private static void ValidateHash(string value, string parameterName)
    {
        if (value is null || value.Length != AuthConstants.TokenHashLength || !value.All(Uri.IsHexDigit))
            throw new ArgumentException("A 64-character hexadecimal SHA-256 digest is required.", parameterName);
    }

    private static SqlParameter IntParameter(string name, int value) => new(name, SqlDbType.Int) { Value = value };
    private static SqlParameter NVarCharParameter(string name, string value, int size) => new(name, SqlDbType.NVarChar, size) { Value = value };
    private static SqlParameter CharParameter(string name, string value, int size) => new(name, SqlDbType.Char, size) { Value = value };
    private static SqlParameter DateTimeParameter(string name, DateTime value) => new(name, SqlDbType.DateTime2) { Value = value };
}

public sealed record AuthOwnerRegistrationDbResult(bool Success, int UserId, int RestaurantId, int SubscriptionId, string Message);
