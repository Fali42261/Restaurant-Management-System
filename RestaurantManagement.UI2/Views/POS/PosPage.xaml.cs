using System.Collections.ObjectModel;
using System.Globalization;
using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class PosPage : ContentPage
{
    private readonly IPosOrderService _orders;
    private readonly ObservableCollection<PosOrderLineInput> _cart = [];
    private readonly ObservableCollection<PosOrderListItem> _recent = [];

    public PosPage(IPosOrderService orders)
    {
        InitializeComponent();
        _orders = orders;
        OrderTypePicker.ItemsSource = new[] { "DineIn", "Takeaway", "Delivery", "Online" };
        OrderTypePicker.SelectedIndex = 0;
        FoodTypePicker.ItemsSource = new[] { "Veg", "Non-Veg" };
        FoodTypePicker.SelectedIndex = 0;
        PaymentPicker.ItemsSource = new[] { "Cash", "Card", "UPI", "Online" };
        CartList.ItemsSource = _cart.Select(ToCartDisplay).ToList();
        OrdersList.ItemsSource = _recent;
        _ = LoadOrdersAsync();
    }

    private void OnAddItemClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ItemNameEntry.Text) ||
            !decimal.TryParse(ItemPriceEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price < 0)
        {
            ShowMessage("Enter an item name and a valid non-negative price.");
            return;
        }
        if (!int.TryParse(QuantityEntry.Text, out var quantity) || quantity < 1)
        {
            ShowMessage("Quantity must be at least 1.");
            return;
        }
        var addOns = (AddOnsEntry.Text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        _cart.Add(new PosOrderLineInput(Guid.NewGuid().ToString("N"), ItemNameEntry.Text.Trim(),
            FoodTypePicker.SelectedItem?.ToString() ?? "Veg", quantity, price, VariantEntry.Text?.Trim(),
            addOns.Length == 0 ? null : System.Text.Json.JsonSerializer.Serialize(addOns), NotesEntry.Text?.Trim()));
        CartList.ItemsSource = _cart.Select(ToCartDisplay).ToList();
        ItemNameEntry.Text = string.Empty;
        ItemPriceEntry.Text = string.Empty;
        QuantityEntry.Text = "1";
        VariantEntry.Text = string.Empty;
        AddOnsEntry.Text = string.Empty;
        NotesEntry.Text = string.Empty;
        MessageLabel.IsVisible = false;
    }

    private async void OnSaveOrderClicked(object sender, EventArgs e)
    {
        if (_cart.Count == 0) { ShowMessage("Add at least one item to the cart."); return; }
        if (!decimal.TryParse(TaxEntry.Text ?? "0", NumberStyles.Number, CultureInfo.InvariantCulture, out var tax) ||
            !decimal.TryParse(DiscountEntry.Text ?? "0", NumberStyles.Number, CultureInfo.InvariantCulture, out var discount))
        { ShowMessage("Enter valid tax and discount values."); return; }

        try
        {
            var order = await _orders.CreateOrderAsync(new CreatePosOrderInput(
                OrderTypePicker.SelectedItem?.ToString() ?? "DineIn",
                TableEntry.Text?.Trim(), CustomerEntry.Text?.Trim(), tax, discount,
                _cart.ToArray(), PaymentPicker.SelectedItem?.ToString()));
            _cart.Clear();
            CartList.ItemsSource = Array.Empty<CartDisplayItem>();
            await LoadOrdersAsync();
            ShowMessage($"Saved locally: {order.OrderNumber}. Bill: BILL-{order.OrderNumber}. KOT created and sync queued.");
        }
        catch (Exception ex) { ShowMessage(ex.Message); }
    }

    public Task RefreshOrdersAsync() => LoadOrdersAsync();

    private async Task LoadOrdersAsync()
    {
        try
        {
            var orders = await _orders.GetOrdersAsync();
            _recent.Clear();
            foreach (var order in orders)
                _recent.Add(new PosOrderListItem(order.OrderNumber, order.OrderType, $"₹{order.TotalMinor / 100m:0.00}"));
        }
        catch (Exception ex) { ShowMessage(ex.Message); }
    }

    private void ShowMessage(string message)
    {
        MessageLabel.Text = message;
        MessageLabel.IsVisible = true;
    }

    private static CartDisplayItem ToCartDisplay(PosOrderLineInput item) => new(item.Name, $"₹{item.UnitPrice * item.Quantity:0.00}", item.FoodType, item.FoodType == "Veg" ? "#16865B" : "#C43D3D");
    private sealed record CartDisplayItem(string Name, string DisplayPrice, string FoodType, string FoodTypeColor);
    private sealed record PosOrderListItem(string OrderNumber, string OrderType, string TotalDisplay);
}
