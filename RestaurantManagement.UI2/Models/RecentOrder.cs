namespace RestaurantManagement.UI2.Models;

public sealed class RecentOrder
{
    public string OrderNumber { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string OrderType { get; init; } = string.Empty;
    public string Amount { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StatusColor { get; init; } = "#16865B";
}