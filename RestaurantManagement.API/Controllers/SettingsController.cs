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
    private const string DefaultSettings = """
    {"general":{"language":"English","timezone":"Asia/Kolkata","dateFormat":"dd/MM/yyyy","timeFormat":"12-hour"},"storeProfile":{"storeName":"","currency":"INR","contactEmail":"","phoneNumber":"","address":"","businessHours":{"Monday":{"isOpen":true,"opensAt":"09:00","closesAt":"18:00"},"Tuesday":{"isOpen":true,"opensAt":"09:00","closesAt":"18:00"},"Wednesday":{"isOpen":true,"opensAt":"09:00","closesAt":"18:00"},"Thursday":{"isOpen":true,"opensAt":"09:00","closesAt":"18:00"},"Friday":{"isOpen":true,"opensAt":"09:00","closesAt":"18:00"},"Saturday":{"isOpen":true,"opensAt":"09:00","closesAt":"18:00"},"Sunday":{"isOpen":false,"opensAt":"09:00","closesAt":"18:00"}}},"paymentMethods":{"cash":true,"card":false,"upi":false},"taxesReceipts":{"gstEnabled":false,"gstRate":"0","receiptFooter":""},"usersRoles":{"role":"Owner"},"notifications":{"newOrder":true,"orderStatus":true,"dailySummary":false}}
    """;
    public SettingsController(IConfiguration configuration) => _configuration = configuration;
    private readonly IConfiguration _configuration;
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT SettingsJson FROM dbo.OwnerSettings WHERE OwnerId = @OwnerId;", connection);
        command.Parameters.AddWithValue("@OwnerId", GetOwnerId());
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Content(value as string ?? DefaultSettings, "application/json");
    }
    [HttpPut]
    public async Task<IActionResult> Save([FromBody] JsonElement settings, CancellationToken cancellationToken)
    {
        if (settings.ValueKind != JsonValueKind.Object) return BadRequest(new { message = "Settings payload must be a JSON object." });
        var json = settings.GetRawText();
        if (json.Length > 100_000) return BadRequest(new { message = "Settings payload is too large." });
        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        const string sql = """
        UPDATE dbo.OwnerSettings SET SettingsJson = @SettingsJson, UpdatedAtUtc = SYSUTCDATETIME() WHERE OwnerId = @OwnerId;
        IF @@ROWCOUNT = 0 INSERT INTO dbo.OwnerSettings (OwnerId, SettingsJson) VALUES (@OwnerId, @SettingsJson);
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
        return Guid.TryParse(value, out var ownerId) ? ownerId : throw new UnauthorizedAccessException("Invalid owner identifier.");
    }
    private string GetConnectionString()
    {
        var value = _configuration.GetConnectionString(ApiConfiguration.Keys.DefaultConnectionName);
        return string.IsNullOrWhiteSpace(value) ? throw new InvalidOperationException("SQL Server connection string is not configured.") : value;
    }
}
