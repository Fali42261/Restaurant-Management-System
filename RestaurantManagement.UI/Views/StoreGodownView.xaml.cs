using System.Collections.ObjectModel;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.Services;

namespace RestaurantManagement.UI.Views;

public partial class StoreGodownView : ContentView
{
    private readonly InventoryApiService _service = new();
    public ObservableCollection<InventoryItemDto> Items { get; } = [];
    public ObservableCollection<StockMovementDto> RecentMovements { get; } = [];

    public StoreGodownView()
    {
        InitializeComponent();
        BindingContext = this;
    }

    public async Task LoadAsync() => await LoadItemsAsync();

    private async Task LoadItemsAsync(string? search = null)
    {
        try
        {
            StatusLabel.Text = "Loading inventory from API...";
            var rows = await _service.GetItemsAsync(search);
            Items.Clear();
            foreach (var item in rows)
                Items.Add(item);

            TotalItemsLabel.Text = Items.Count.ToString();
            LowStockLabel.Text = Items.Count(x => x.IsActive && x.CurrentStock <= x.ReorderLevel).ToString();
            StockValueLabel.Text = Items.Where(x => x.IsActive)
                .Sum(x => x.CurrentStock * x.CostPrice)
                .ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-IN"));

            await LoadRecentMovementsAsync();
            StatusLabel.Text = $"Live API data loaded. Showing {Items.Count} item(s).";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Could not load inventory: {ex.Message}";
            await ShowAlertAsync("Inventory load failed", ex.Message);
        }
    }

    private async Task LoadRecentMovementsAsync()
    {
        try
        {
            var rows = await _service.GetMovementsAsync();
            RecentMovements.Clear();
            foreach (var movement in rows.Take(8))
                RecentMovements.Add(movement);
        }
        catch (Exception ex)
        {
            RecentMovements.Clear();
            StatusLabel.Text = $"Inventory loaded; movement history unavailable: {ex.Message}";
        }
    }

    private async void RefreshClicked(object sender, EventArgs e) => await LoadItemsAsync();
    private async void SearchClicked(object sender, EventArgs e) => await LoadItemsAsync(SearchEntry.Text);
    private async void SearchCompleted(object sender, EventArgs e) => await LoadItemsAsync(SearchEntry.Text);

    private async void AddItemClicked(object sender, EventArgs e)
    {
        var name = await PromptAsync("Add inventory item", "Item name");
        if (string.IsNullOrWhiteSpace(name)) return;
        var unit = await PromptAsync("Add inventory item", "Unit (kg, litre, pcs)");
        if (string.IsNullOrWhiteSpace(unit)) return;
        var openingText = await PromptAsync("Opening stock", "Enter opening quantity", "0");
        var reorderText = await PromptAsync("Reorder level", "Alert when stock reaches", "0");
        var costText = await PromptAsync("Cost price", "Cost per unit (₹)", "0");

        if (!decimal.TryParse(openingText, out var opening) || !decimal.TryParse(reorderText, out var reorder) ||
            !decimal.TryParse(costText, out var cost) || opening < 0 || reorder < 0 || cost < 0)
        {
            await ShowAlertAsync("Invalid details", "Stock, reorder level and cost price must be valid non-negative numbers.");
            return;
        }

        try
        {
            await _service.CreateItemAsync(name.Trim(), unit.Trim(), opening, reorder, cost);
            await LoadItemsAsync(SearchEntry.Text);
            await ShowAlertAsync("Item added", $"{name.Trim()} has been added to inventory.");
        }
        catch (Exception ex) { await ShowAlertAsync("Item not added", ex.Message); }
    }

    private async void EditItemClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: InventoryItemDto item }) return;
        var name = await PromptAsync("Edit inventory item", "Item name", item.Name);
        if (string.IsNullOrWhiteSpace(name)) return;
        var unit = await PromptAsync("Edit inventory item", "Unit", item.Unit);
        if (string.IsNullOrWhiteSpace(unit)) return;
        var reorderText = await PromptAsync("Reorder level", "Alert when stock reaches", item.ReorderLevel.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var costText = await PromptAsync("Cost price", "Cost per unit (₹)", item.CostPrice.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!decimal.TryParse(reorderText, out var reorder) || !decimal.TryParse(costText, out var cost) || reorder < 0 || cost < 0)
        {
            await ShowAlertAsync("Invalid details", "Reorder level and cost price must be valid non-negative numbers.");
            return;
        }

        try
        {
            await _service.UpdateItemAsync(item, name.Trim(), unit.Trim(), reorder, cost);
            await LoadItemsAsync(SearchEntry.Text);
        }
        catch (Exception ex) { await ShowAlertAsync("Item not updated", ex.Message); }
    }

    private async void ArchiveItemClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: InventoryItemDto item }) return;
        if (!await ConfirmAsync("Archive item", $"Archive {item.Name}? It will no longer appear in the active inventory list.")) return;
        try
        {
            await _service.ArchiveItemAsync(item.ItemId);
            await LoadItemsAsync(SearchEntry.Text);
        }
        catch (Exception ex) { await ShowAlertAsync("Item not archived", ex.Message); }
    }

    private async void StockInClicked(object sender, EventArgs e) => await RecordMovementAsync(sender, "IN");
    private async void StockOutClicked(object sender, EventArgs e) => await RecordMovementAsync(sender, "OUT");

    private async Task RecordMovementAsync(object sender, string type)
    {
        if (sender is not Button { BindingContext: InventoryItemDto item }) return;
        var quantityText = await PromptAsync(type == "IN" ? "Stock IN" : "Stock OUT", "Quantity", "1");
        if (!decimal.TryParse(quantityText, out var quantity) || quantity <= 0)
        {
            await ShowAlertAsync("Invalid quantity", "Enter a quantity greater than zero.");
            return;
        }
        var reference = await PromptAsync("Stock movement", "Reference (optional)");
        var notes = await PromptAsync("Stock movement", "Notes (optional)");
        try
        {
            await _service.RecordMovementAsync(item.ItemId, type, quantity, reference, notes);
            await LoadItemsAsync(SearchEntry.Text);
            await ShowAlertAsync(type == "IN" ? "Stock received" : "Stock issued", $"{quantity:0.###} {item.Unit} recorded for {item.Name}.");
        }
        catch (Exception ex) { await ShowAlertAsync("Stock not updated", ex.Message); }
    }

    private async void MovementHistoryClicked(object sender, EventArgs e) => await ShowMovementHistoryAsync(null);

    private async void ItemHistoryClicked(object sender, EventArgs e)
    {
        if (sender is Button { BindingContext: InventoryItemDto item })
            await ShowMovementHistoryAsync(item);
    }

    private async Task ShowMovementHistoryAsync(InventoryItemDto? item)
    {
        try
        {
            var rows = await _service.GetMovementsAsync(item?.ItemId);
            var recent = rows.Take(20).ToList();
            if (recent.Count == 0)
            {
                await ShowAlertAsync("Movement history", "No stock movements found.");
                return;
            }

            var lines = recent.Select(x =>
                $"{x.CreatedAt.ToLocalTime():dd MMM, hh:mm tt}  {x.MovementType} {x.Quantity:0.###}  {x.ItemName}\n{x.Reference} {x.Notes}".Trim());
            await ShowAlertAsync(item is null ? "Recent stock movements" : $"History: {item.Name}", string.Join("\n\n", lines));
        }
        catch (Exception ex) { await ShowAlertAsync("History unavailable", ex.Message); }
    }

    private Task<string?> PromptAsync(string title, string message, string initial = "") =>
        HostPage is { } page ? page.DisplayPromptAsync(title, message, "Save", "Cancel", initialValue: initial) : Task.FromResult<string?>(null);

    private Task<bool> ConfirmAsync(string title, string message) =>
        HostPage is { } page ? page.DisplayAlert(title, message, "Confirm", "Cancel") : Task.FromResult(false);

    private Task ShowAlertAsync(string title, string message) =>
        HostPage is { } page ? page.DisplayAlert(title, message, "OK") : Task.CompletedTask;

    private Page? HostPage => Application.Current?.Windows.FirstOrDefault()?.Page;
}