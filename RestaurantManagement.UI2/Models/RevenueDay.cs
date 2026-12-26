using Microsoft.Maui.Graphics;

namespace RestaurantManagement.UI2.Models;

public sealed class RevenueDay
{
    public string Day { get; init; } = string.Empty;
    public double BarHeight { get; init; }
    public Color BarColor { get; init; } = Color.FromArgb("#DCDCF0");
}