using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SwapDigit.Application.Configuration;

namespace SwapDigit.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize]
public sealed class SettingsController(IConfiguration configuration) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string DefaultSettings = """
    {"general":{"language":"English","timezone":"Asia/Kolkata","dateFormat":"dd/MM/yyyy","timeFormat":"12-hour"},"storeProfile":{"storeName":"","currency":"INR","contactEmail":"","phoneNumber":"","address":"","businessHours":{}},"paymentMethods":{"cash":true,"card":false,"upi":false},"taxesReceipts":{"gstEnabled":false,"gstRate":"0","receiptFooter":""},"usersRoles":{"role":"Owner"},"notifications":{"newOrder":true,"orderStatus":true,"dailySummary":false}}
    """;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var ownerId = GetOwnerId();
        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT SettingsJson FROM dbo.OwnerSettings WHERE OwnerId = @OwnerId;", connection);
        command.Parameters.AddWithValue("@OwnerId", ownerId);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        var json = value as string ?? DefaultSettings;
        return Content(json, "application/json");
    }

    [HttpPut]
    public async Task<IActionResult> Save([FromBody] JsonElement settings, CancellationToken cancellationToken)
    {
        if (settings.ValueKind != JsonValueKind.Object)
            return BadRequest(new { message = "Settings payload must be a JSON object." });

        var json = settings.GetRawText();
        if (json.Length > 100_000)
            return BadRequest(new { message = "Settings payload is too large." });

        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        const string sql = """
        UPDATE dbo.OwnerSettings SET SettingsJson = @SettingsJson, UpdatedAtUtc = SYSUTCDATETIME()
        WHERE OwnerId = @OwnerId;
        IF @@ROWCOUNT = 0
            INSERT INTO dbo.OwnerSettings (OwnerId, SettingsJson) VALUES (@OwnerId, @SettingsJson);
        """;
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@OwnerId", GetOwnerId());
        command.Parameters.Add("@SettingsJson", System.Data.SqlDbType.NVarChar, -1).Value = json;
        await command.ExecuteNonQueryAsync(cancellationToken);
        return Ok(new { message = "Settings saved successfully." });
    }

    private Guid GetOwnerId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var ownerId)
            ? ownerId
            : throw new UnauthorizedAccessException("The access token does not contain a valid owner identifier.");
    }

    private string GetConnectionString()
    {
        var value = configuration.GetConnectionString(ApiConfiguration.Keys.DefaultConnectionName);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException("The SQL Server connection string is not configured.");
        return value;
    }
}
