using System.Text.Json.Serialization;

namespace RestaurantManagement.UI2.Models;

public sealed class SettingsDocument
{
    public ProfileSettings ProfileSettings { get; set; } = new();
    public GeneralSettings General { get; set; } = new();
    // Kept for compatibility with settings already stored by the current API.
    public StoreProfileSettings StoreProfile { get; set; } = new();
    public TaxReceiptSettings TaxesReceipts { get; set; } = new();
    public UsersRolesSettings UsersRoles { get; set; } = new();
    public NotificationSettings Notifications { get; set; } = new();
}

public sealed class ProfileSettings
{
    public string RestaurantName { get; set; } = "";
    public string Email { get; set; } = "";
    public string MobileNumber { get; set; } = "";
    public string AlternativeNumber { get; set; } = "";
    public string Address { get; set; } = "";
    public string Pincode { get; set; } = "";
    public string ProfileImageBase64 { get; set; } = "";
    public string Rating { get; set; } = "";
    public string GstNumber { get; set; } = "";
}

public sealed class GeneralSettings
{
    public string Language { get; set; } = "English";
    public string Timezone { get; set; } = "Asia/Kolkata";
    public string DateFormat { get; set; } = "dd/MM/yyyy";
    public string TimeFormat { get; set; } = "12-hour";
    public string Currency { get; set; } = "INR";
}

public sealed class StoreProfileSettings
{
    // Legacy fields are retained so existing saved settings can be migrated safely.
    public string StoreName { get; set; } = "";
    public string Currency { get; set; } = "INR";
    public string ContactEmail { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string Address { get; set; } = "";
    public Dictionary<string, BusinessDaySettings> BusinessHours { get; set; } = new()
    {
        ["Monday"] = new(), ["Tuesday"] = new(), ["Wednesday"] = new(),
        ["Thursday"] = new(), ["Friday"] = new(), ["Saturday"] = new(),
        ["Sunday"] = new() { IsOpen = false }
    };
}

public sealed class BusinessDaySettings
{
    public bool IsOpen { get; set; } = true;
    public string OpensAt { get; set; } = "09:00";
    public string ClosesAt { get; set; } = "18:00";

    [JsonIgnore]
    public TimeSpan OpensAtTime
    {
        get => TimeSpan.TryParse(OpensAt, out var value) ? value : new TimeSpan(9, 0, 0);
        set => OpensAt = value.ToString(@"hh\\:mm");
    }

    [JsonIgnore]
    public TimeSpan ClosesAtTime
    {
        get => TimeSpan.TryParse(ClosesAt, out var value) ? value : new TimeSpan(18, 0, 0);
        set => ClosesAt = value.ToString(@"hh\\:mm");
    }
}

public sealed class TaxReceiptSettings
{
    public bool GstEnabled { get; set; }
    public string GstRate { get; set; } = "0";
    public string ReceiptFooter { get; set; } = "";
}

public sealed class UsersRolesSettings
{
    public string Role { get; set; } = "Owner";
}

public sealed class NotificationSettings
{
    public bool NewOrder { get; set; } = true;
    public bool OrderStatus { get; set; } = true;
    public bool DailySummary { get; set; }
}
