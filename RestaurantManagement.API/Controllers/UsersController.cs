using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles = "Owner,Manager"), Route("api/v1/users")]
public sealed class UsersController(SqlDataAccess db, IPasswordHasher<string> hasher) : ApiControllerBase(db)
{
    [HttpGet("staff")]
    public async Task<IActionResult> Staff([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25, [FromQuery] string? search = null)
    {
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });

        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var rows = await Db.QueryProcedureAsync(
            "dbo.usp_Staff_ListPaged",
            P("@PageNumber", page),
            P("@PageSize", size + 1),
            P("@Search", string.IsNullOrWhiteSpace(search) ? null : search.Trim()),
            P("@RestaurantId", CurrentRestaurantId),
            P("@ActorRole", User.IsInRole("Owner") ? "Owner" : "Manager"));

        var hasMore = rows.Count > size;
        if (hasMore) rows.RemoveAt(size);
        return Success(new { items = rows, pageNumber = page, pageSize = size, hasMore });
    }

    [HttpPost("staff")]
    public async Task<IActionResult> CreateStaff([FromBody] CreateStaffRequest request)
    {
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 150 ||
            !System.Net.Mail.MailAddress.TryCreate(request.Email, out _) ||
            !ValidMobile(request.MobileNumber) || !Strong(request.Password))
            return BadRequest(new { success = false, message = "Enter valid staff details and a strong password." });
        if (request.Role is not ("Manager" or "Staff") ||
            (User.IsInRole("Manager") && request.Role != "Staff"))
            return Forbid();

        var email = request.Email.Trim().ToLowerInvariant();
        var hash = hasher.HashPassword(email, request.Password);
        var rows = await Db.QueryProcedureAsync("dbo.usp_Staff_Create",
            P("@FullName", request.FullName.Trim()),
            P("@Email", email),
            P("@MobileNumber", request.MobileNumber.Trim()),
            P("@PasswordHash", hash),
            P("@RoleName", request.Role),
            P("@RestaurantId", CurrentRestaurantId),
            P("@CreatedBy", CurrentUserId));

        var code = ResultCode(rows);
        if (code == 2)
            return Conflict(new { success = false, message = "Email or mobile number is already registered." });
        if (code != 1)
            return BadRequest(new { success = false, message = "Selected staff role is not valid." });
        return CreatedResult(rows[0]);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateStaff(int id, [FromBody] UpdateStaffRequest request)
    {
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });
        if (id <= 0 || string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 150 ||
            !System.Net.Mail.MailAddress.TryCreate(request.Email, out _) || !ValidMobile(request.MobileNumber))
            return BadRequest(new { success = false, message = "Enter valid staff details." });
        if (request.Role is not ("Manager" or "Staff"))
            return BadRequest(new { success = false, message = "Select a valid role." });

        var actorRole = User.IsInRole("Owner") ? "Owner" : "Manager";
        var rows = await Db.QueryProcedureAsync("dbo.usp_Staff_Update",
            P("@UserId", id),
            P("@FullName", request.FullName.Trim()),
            P("@Email", request.Email.Trim().ToLowerInvariant()),
            P("@MobileNumber", request.MobileNumber.Trim()),
            P("@RoleName", request.Role),
            P("@IsActive", request.IsActive),
            P("@RestaurantId", CurrentRestaurantId),
            P("@UpdatedBy", CurrentUserId),
            P("@ActorRole", actorRole));

        return ResultCode(rows) switch
        {
            1 => Success(null, "Staff account updated."),
            2 => Conflict(new { success = false, message = "Email or mobile number is already registered." }),
            3 => Forbid(),
            _ => NotFound(new { success = false, message = "Staff member was not found in this restaurant." })
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteStaff(int id)
    {
        if (CurrentRestaurantId <= 0)
            return BadRequest(new { success = false, message = "Select a restaurant first." });
        if (id <= 0) return BadRequest(new { success = false, message = "Invalid staff member." });

        var actorRole = User.IsInRole("Owner") ? "Owner" : "Manager";
        var rows = await Db.QueryProcedureAsync("dbo.usp_Staff_Delete",
            P("@UserId", id),
            P("@RestaurantId", CurrentRestaurantId),
            P("@DeletedBy", CurrentUserId),
            P("@ActorRole", actorRole));

        return ResultCode(rows) switch
        {
            1 => Success(null, "Staff access removed."),
            3 => Forbid(),
            _ => NotFound(new { success = false, message = "Staff member was not found in this restaurant." })
        };
    }

    private static int ResultCode(List<Dictionary<string, object?>> rows) =>
        rows.Count > 0 && rows[0].TryGetValue("ResultCode", out var value) && int.TryParse(value?.ToString(), out var code)
            ? code
            : 0;

    private static bool ValidMobile(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim();
        if (normalized.StartsWith("+")) normalized = normalized[1..];
        return normalized.Length is >= 10 and <= 15 && normalized.All(char.IsDigit);
    }

    private static bool Strong(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length >= 8 &&
        value.Any(char.IsUpper) && value.Any(char.IsLower) &&
        value.Any(char.IsDigit) && value.Any(c => !char.IsLetterOrDigit(c));
}
