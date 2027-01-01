namespace RestaurantManagement.UI2.Models;
public sealed class SettingsDocument
{
    public GeneralSettings General { get; set; } = new();
    public StoreProfileSettings StoreProfile { get; set; } = new();
    public PaymentMethodsSettings PaymentMethods { get; set; } = new();
    public TaxReceiptSettings TaxesReceipts { get; set; } = new();
    public UsersRolesSettings UsersRoles { get; set; } = new();
    public NotificationSettings Notifications { get; set; } = new();
}
public sealed class GeneralSettings
{
    public string Language { get; set; } = "English";
    public string Timezone { get; set; } = "Asia/Kolkata";
    public string DateFormat { get; set; } = "dd/MM/yyyy";
    public string TimeFormat { get; set; } = "12-hour";
}
public sealed class StoreProfileSettings
{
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
}
public sealed class PaymentMethodsSettings { public bool Cash { get; set; } = true; public bool Card { get; set; } public bool Upi { get; set; } }
public sealed class TaxReceiptSettings { public bool GstEnabled { get; set; } public string GstRate { get; set; } = "0"; public string ReceiptFooter { get; set; } = ""; }
public sealed class UsersRolesSettings { public string Role { get; set; } = "Owner"; }
public sealed class NotificationSettings { public bool NewOrder { get; set; } = true; public bool OrderStatus { get; set; } = true; public bool DailySummary { get; set; } }
