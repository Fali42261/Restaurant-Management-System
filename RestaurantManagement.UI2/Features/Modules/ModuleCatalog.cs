namespace RestaurantManagement.UI2.Features.Modules;
public static class ModuleCatalog
{
    public static IReadOnlyList<ModuleItem> All { get; } =
    [
        new("Dashboard", "Business overview and daily performance.", "▦"),
        new("Floor & Tables", "Manage floors, table status and seating.", "▤"),
        new("POS Billing", "Create orders and process payments.", "₹"),
        new("KOT / Kitchen", "Track kitchen tickets and preparation.", "♨"),
        new("Orders", "Review and manage restaurant orders.", "≡"),
        new("Reservations", "Manage guest bookings and schedules.", "◷"),
        new("Menu", "Manage categories, items and food types.", "☷"),
        new("Inventory", "Track stock, ingredients and suppliers.", "▥"),
        new("Sales & Bills", "Review invoices and sales transactions.", "▧"),
        new("Reports", "View business and operational reports.", "▨"),
        new("Customers", "Maintain guest profiles and history.", "♙"),
        new("Staff", "Manage employees and roles.", "♟"),
        new("Notifications", "View alerts and operational updates.", "♧"),
        new("Subscription", "Manage plan and subscription details.", "◇"),
        new("Settings", "Configure restaurant preferences.", "⚙")
    ];
}