namespace RestaurantManagement.UI.Models;

public sealed class StaffListResponse
{
    public List<StaffRecord> Items { get; set; } = [];
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public bool HasMore { get; set; }
}

public sealed class StaffRecord
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MobileNumber { get; set; } = string.Empty;
    public string Role { get; set; } = "Staff";
    public bool IsActive { get; set; }
    public string StatusText => IsActive ? "Active" : "Inactive";
    public string StatusActionText => IsActive ? "Deactivate" : "Activate";
    public Microsoft.Maui.Graphics.Color StatusColor => IsActive ? Microsoft.Maui.Graphics.Color.FromArgb("#17804A") : Microsoft.Maui.Graphics.Color.FromArgb("#B42318");
}

public sealed record StaffCreateRequest(string FullName, string Email, string MobileNumber, string Password, string Role);
public sealed record StaffUpdateRequest(string FullName, string Email, string MobileNumber, string Role, bool IsActive);
