namespace RestaurantManagement.UI2.Models;

public sealed class DashboardStat
{
    public string Title { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public string Trend { get; init; } = string.Empty;
    public string TrendColor { get; init; } = "#16865B";
    public string Icon { get; init; } = string.Empty;
}