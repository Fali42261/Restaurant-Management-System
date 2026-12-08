using System.Collections.ObjectModel;
using System.Globalization;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.Services;

namespace RestaurantManagement.UI.Views;

public partial class StoreGodownView : ContentView
{
    private InventoryItemDto? _editingItem;
    private readonly InventoryApiService _inventory = new();
    public ObservableCollection<InventoryItemDto> Items { get; } = [];
    public ObservableCollection<StockMovementDto> RecentMovements { get; } = [];

    public StoreGodownView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => ConfigureResponsiveLayout();
        BindingContext = this;
        RefreshSummary();
    }

    private void ConfigureResponsiveLayout()
    {
        if (Width <= 0 || Height <= 0) return;
        var columns = Width < 420 ? 1 : Width < 720 ? 2 : 3;
        StoreSummaryGrid.ColumnDefinitions.Clear();
        StoreSummaryGrid.RowDefinitions.Clear();
        for (var column = 0; column < columns; column++)
            StoreSummaryGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (var i = 0; i < StoreSummaryGrid.Children.Count; i++)
        {
            Grid.SetColumn((BindableObject)StoreSummaryGrid.Children[i], i % columns);
            Grid.SetRow((BindableObject)StoreSummaryGrid.Children[i], i / columns);
        }
        var rows = (int)Math.Ceiling(StoreSummaryGrid.Children.Count / (double)columns);
        for (var row = 0; row < rows; row++)
            StoreSummaryGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        ItemPopupCard.WidthRequest = Math.Max(220, Math.Min(520, Width - 24));
        ItemPopupCard.MaximumHeightRequest = Math.Max(260, Height - 24);
    }

    public async Task LoadAsync()
    {
        await LoadInventoryAsync();
    }

    private async Task LoadInventoryAsync()
    {
        StatusLabel.Text = "Loading inventory from API...";
        Items.Clear();
        RecentMovements.Clear();
        try
        {
            var items = await _inventory.GetItemsAsync(SearchEntry.Text);
            foreach (var item in items.Where(x => x.IsActive))
                Items.Add(item);

            var movements = await _inventory.GetMovementsAsync();
            foreach (var movement in movements.OrderByDescending(x => x.CreatedAt).Take(30))
                RecentMovements.Add(movement);

            ItemsList.ItemsSource = Items;
            RefreshSummary();
            StatusLabel.Text = Items.Count == 0
                ? "No inventory data found."
                : $"{Items.Count} inventory item(s) loaded from the database.";
        }
        catch (Exception ex)
        {
            Items.Clear();
            RecentMovements.Clear();
            ItemsList.ItemsSource = Items;
            RefreshSummary();
            StatusLabel.Text = "No inventory data available.";
            await ShowAlertAsync("Inventory unavailable", ex.Message);
        }
    }

    private void RefreshSummary()
    {
        TotalItemsLabel.Text = Items.Count(x => x.IsActive).ToString();
        LowStockLabel.Text = Items.Count(x => x.IsActive && x.CurrentStock <= x.ReorderLevel).ToString();
        StockValueLabel.Text = Items.Where(x => x.IsActive).Sum(x => x.CurrentStock * x.CostPrice)
            .ToString("C0", CultureInfo.GetCultureInfo("en-IN"));
    }

    private async void RefreshClicked(object sender, EventArgs e) => await LoadInventoryAsync();

    private void SearchCompleted(object sender, EventArgs e)
    {
        var term = SearchEntry.Text?.Trim() ?? "";
        ItemsList.ItemsSource = string.IsNullOrWhiteSpace(term)
            ? Items.Where(x => x.IsActive).ToList()
            : Items.Where(x => x.IsActive && x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void AddItemClicked(object sender, EventArgs e)
    {
        _editingItem = null;
        PopupTitle.Text = "Add Inventory Item";
        SaveItemButton.Text = "Add Item";
        ItemNameEntry.Text = "";
        CategoryEntry.Text = "";
        UnitEntry.Text = "kg";
        OpeningStockEntry.Text = "0";
        ReorderEntry.Text = "0";
        CostEntry.Text = "0";
        OpeningStockEntry.IsEnabled = true;
        ItemPopup.IsVisible = true;
    }

    private void EditItemClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: InventoryItemDto item }) return;
        _editingItem = item;
        PopupTitle.Text = "Edit Inventory Item";
        SaveItemButton.Text = "Update Item";
        ItemNameEntry.Text = item.Name;
        CategoryEntry.Text = "";
        UnitEntry.Text = item.Unit;
        OpeningStockEntry.Text = item.CurrentStock.ToString(CultureInfo.InvariantCulture);
        OpeningStockEntry.IsEnabled = false;
        ReorderEntry.Text = item.ReorderLevel.ToString(CultureInfo.InvariantCulture);
        CostEntry.Text = item.CostPrice.ToString(CultureInfo.InvariantCulture);
        ItemPopup.IsVisible = true;
    }

    private async void SaveItemPopup(object sender, EventArgs e)
    {
        var name = ItemNameEntry.Text?.Trim() ?? "";
        var unit = UnitEntry.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(unit) ||
            !decimal.TryParse(OpeningStockEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var stock) ||
            !decimal.TryParse(ReorderEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var reorder) ||
            !decimal.TryParse(CostEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) ||
            stock < 0 || reorder < 0 || cost < 0)
        {
            await ShowAlertAsync("Check item details", "Enter name, unit and valid non-negative stock, reorder and cost values.");
            return;
        }

        try
        {
            if (_editingItem is null)
                await _inventory.CreateItemAsync(name, unit, stock, reorder, cost);
            else
                await _inventory.UpdateItemAsync(_editingItem, name, unit, reorder, cost);

            ItemPopup.IsVisible = false;
            _editingItem = null;
            await LoadInventoryAsync();
            StatusLabel.Text = "Inventory item saved to the database.";
        }
        catch (Exception ex)
        {
            await ShowAlertAsync("Unable to save inventory item", ex.Message);
        }
    }

    private void CancelItemPopup(object sender, EventArgs e)
    {
        ItemPopup.IsVisible = false;
        _editingItem = null;
    }

    private async void StockInClicked(object sender, EventArgs e) => await RecordMovementAsync(sender, "IN");
    private async void StockOutClicked(object sender, EventArgs e) => await RecordMovementAsync(sender, "OUT");

    private async Task RecordMovementAsync(object sender, string type)
    {
        if (sender is not Button { BindingContext: InventoryItemDto item }) return;
        var raw = await PromptAsync(type == "IN" ? "Stock IN" : "Stock OUT", $"Quantity ({item.Unit})", "1");
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity) || quantity <= 0)
        {
            if (raw is not null) await ShowAlertAsync("Invalid quantity", "Enter a quantity greater than zero.");
            return;
        }
        var reference = await PromptAsync("Stock movement", "Reference (optional)");
        try
        {
            await _inventory.RecordMovementAsync(item.ItemId, type, quantity, reference, "Recorded from Store/Godown");
            await LoadInventoryAsync();
            StatusLabel.Text = $"Stock {type} saved to the database.";
        }
        catch (Exception ex)
        {
            await ShowAlertAsync("Unable to record stock movement", ex.Message);
        }
    }

    private async void ArchiveItemClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: InventoryItemDto item }) return;
        if (!await ConfirmAsync("Archive item", $"Archive {item.Name}? It will be hidden from the active inventory list.")) return;
        try
        {
            await _inventory.ArchiveItemAsync(item.ItemId);
            await LoadInventoryAsync();
        }
        catch (Exception ex)
        {
            await ShowAlertAsync("Unable to archive item", ex.Message);
        }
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
            var rows = await _inventory.GetMovementsAsync(item?.ItemId);
            var message = rows.Count == 0 ? "No stock movements found." :
                string.Join("\n\n", rows.OrderByDescending(x => x.CreatedAt).Take(20)
                    .Select(x => $"{x.CreatedAt:dd MMM, hh:mm tt}  {x.MovementType} {x.Quantity:0.###}  {x.ItemName}\n{x.Reference} {x.Notes}".Trim()));
            await ShowAlertAsync(item is null ? "Recent stock movements" : $"History: {item.Name}", message);
        }
        catch (Exception ex)
        {
            await ShowAlertAsync("Movement history unavailable", ex.Message);
        }
    }

    private Task<string?> PromptAsync(string title, string message, string initial = "") =>
        HostPage is { } page ? page.DisplayPromptAsync(title, message, "Save", "Cancel", initialValue: initial) : Task.FromResult<string?>(null);
    private Task<bool> ConfirmAsync(string title, string message) =>
        HostPage is { } page ? page.DisplayAlert(title, message, "Confirm", "Cancel") : Task.FromResult(false);
    private Task ShowAlertAsync(string title, string message) =>
        HostPage is { } page ? page.DisplayAlert(title, message, "OK") : Task.CompletedTask;
    private Page? HostPage => Application.Current?.Windows.FirstOrDefault()?.Page;
}
