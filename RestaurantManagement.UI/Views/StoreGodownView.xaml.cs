using System.Collections.ObjectModel;
using System.Globalization;

namespace RestaurantManagement.UI.Views;

public partial class StoreGodownView : ContentView
{
    private StoreInventoryItem? _editingItem;
    public ObservableCollection<StoreInventoryItem> Items { get; } = [];
    public ObservableCollection<StoreStockMovement> RecentMovements { get; } = [];

    public StoreGodownView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => ConfigureResponsiveLayout();
        BindingContext = this;
        SeedSampleInventory();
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

    public Task LoadAsync()
    {
        // Static UI phase: intentionally do not call InventoryApiService.
        RefreshSummary();
        StatusLabel.Text = $"Sample inventory loaded • {Items.Count} items • local demo mode.";
        return Task.CompletedTask;
    }

    private void SeedSampleInventory()
    {
        Items.Clear();
        Items.Add(new("Basmati Rice", "Grains", "kg", 42, 20, 78, true));
        Items.Add(new("Cooking Oil", "Oil & Ghee", "litre", 8, 10, 145, true));
        Items.Add(new("Paneer", "Dairy", "kg", 12, 5, 320, true));
        Items.Add(new("Wheat Flour", "Grains", "kg", 28, 15, 42, true));
        Items.Add(new("Tomato", "Vegetables", "kg", 6, 10, 32, true));
        Items.Add(new("Mineral Water", "Beverages", "pcs", 96, 24, 12, true));
        Items.Add(new("Dishwash Liquid", "Cleaning", "litre", 4, 3, 95, true));
        RecentMovements.Clear();
        RecentMovements.Add(new("IN", "Basmati Rice", 25, DateTime.Now.AddMinutes(-18), "Opening stock", "Demo entry"));
        RecentMovements.Add(new("OUT", "Cooking Oil", 4, DateTime.Now.AddMinutes(-42), "Kitchen issue", "Demo entry"));
        RecentMovements.Add(new("IN", "Paneer", 5, DateTime.Now.AddHours(-2), "Supplier delivery", "Demo entry"));
    }

    private void RefreshSummary()
    {
        TotalItemsLabel.Text = Items.Count(x => x.IsActive).ToString();
        LowStockLabel.Text = Items.Count(x => x.IsActive && x.CurrentStock <= x.ReorderLevel).ToString();
        StockValueLabel.Text = Items.Where(x => x.IsActive).Sum(x => x.CurrentStock * x.CostPrice)
            .ToString("C0", CultureInfo.GetCultureInfo("en-IN"));
    }

    private void RefreshClicked(object sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(SearchEntry.Text))
            ApplySearch();
        RefreshSummary();
        StatusLabel.Text = $"Demo inventory refreshed • {Items.Count(x => x.IsActive)} active items • no API/database connection.";
    }

    private void SearchCompleted(object sender, EventArgs e) => ApplySearch();

    private void ApplySearch()
    {
        var term = SearchEntry.Text?.Trim() ?? "";
        ItemsList.ItemsSource = string.IsNullOrWhiteSpace(term)
            ? Items.Where(x => x.IsActive).ToList()
            : Items.Where(x => x.IsActive && (x.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Category.Contains(term, StringComparison.OrdinalIgnoreCase))).ToList();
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
        if (sender is not Button { BindingContext: StoreInventoryItem item }) return;
        _editingItem = item;
        PopupTitle.Text = "Edit Inventory Item";
        SaveItemButton.Text = "Update Item";
        ItemNameEntry.Text = item.Name;
        CategoryEntry.Text = item.Category;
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
        var category = CategoryEntry.Text?.Trim() ?? "";
        var unit = UnitEntry.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(unit) ||
            !decimal.TryParse(OpeningStockEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var stock) ||
            !decimal.TryParse(ReorderEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var reorder) ||
            !decimal.TryParse(CostEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) ||
            stock < 0 || reorder < 0 || cost < 0)
        {
            await ShowAlertAsync("Check item details", "Enter name, category, unit and valid non-negative stock, reorder and cost values.");
            return;
        }

        if (Items.Any(x => x.IsActive && !ReferenceEquals(x, _editingItem) && x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            await ShowAlertAsync("Duplicate item", "An active inventory item with this name already exists.");
            return;
        }

        if (_editingItem is null)
        {
            var item = new StoreInventoryItem(name, category, unit, stock, reorder, cost, true);
            Items.Insert(0, item);
            if (stock > 0) AddMovement("IN", item, stock, "Opening stock", "New demo item");
        }
        else
        {
            _editingItem.UpdateDetails(name, category, unit, reorder, cost);
        }

        ItemPopup.IsVisible = false;
        _editingItem = null;
        ApplySearch();
        RefreshSummary();
        StatusLabel.Text = "Item saved locally • demo mode only.";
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
        if (sender is not Button { BindingContext: StoreInventoryItem item }) return;
        var raw = await PromptAsync(type == "IN" ? "Stock IN" : "Stock OUT", $"Quantity ({item.Unit})", "1");
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity) || quantity <= 0)
        {
            if (raw is not null) await ShowAlertAsync("Invalid quantity", "Enter a quantity greater than zero.");
            return;
        }
        if (type == "OUT" && quantity > item.CurrentStock)
        {
            await ShowAlertAsync("Insufficient stock", $"Only {item.CurrentStock:0.###} {item.Unit} is available.");
            return;
        }
        var reference = await PromptAsync("Stock movement", "Reference (optional)");
        item.ChangeStock(type == "IN" ? quantity : -quantity);
        AddMovement(type, item, quantity, reference ?? "", "Manual demo movement");
        RefreshSummary();
        StatusLabel.Text = $"{type} {quantity:0.###} {item.Unit} recorded locally for {item.Name}.";
    }

    private void AddMovement(string type, StoreInventoryItem item, decimal quantity, string reference, string notes)
    {
        RecentMovements.Insert(0, new StoreStockMovement(type, item.Name, quantity, DateTime.Now, reference, notes));
        while (RecentMovements.Count > 30) RecentMovements.RemoveAt(RecentMovements.Count - 1);
    }

    private async void ArchiveItemClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: StoreInventoryItem item }) return;
        if (!await ConfirmAsync("Archive item", $"Archive {item.Name}? It will be hidden from the active inventory list.")) return;
        item.IsActive = false;
        ApplySearch();
        RefreshSummary();
        StatusLabel.Text = $"{item.Name} archived locally • demo mode.";
    }

    private async void MovementHistoryClicked(object sender, EventArgs e) => await ShowMovementHistoryAsync(null);
    private async void ItemHistoryClicked(object sender, EventArgs e)
    {
        if (sender is Button { BindingContext: StoreInventoryItem item })
            await ShowMovementHistoryAsync(item);
    }

    private Task ShowMovementHistoryAsync(StoreInventoryItem? item)
    {
        var rows = RecentMovements.Where(x => item is null || x.ItemName == item.Name).Take(20).ToList();
        var message = rows.Count == 0 ? "No stock movements found." :
            string.Join("\n\n", rows.Select(x => $"{x.CreatedAt:dd MMM, hh:mm tt}  {x.MovementType} {x.Quantity:0.###}  {x.ItemName}\n{x.Reference} {x.Notes}".Trim()));
        return ShowAlertAsync(item is null ? "Recent stock movements" : $"History: {item.Name}", message);
    }

    private Task<string?> PromptAsync(string title, string message, string initial = "") =>
        HostPage is { } page ? page.DisplayPromptAsync(title, message, "Save", "Cancel", initialValue: initial) : Task.FromResult<string?>(null);
    private Task<bool> ConfirmAsync(string title, string message) =>
        HostPage is { } page ? page.DisplayAlert(title, message, "Confirm", "Cancel") : Task.FromResult(false);
    private Task ShowAlertAsync(string title, string message) =>
        HostPage is { } page ? page.DisplayAlert(title, message, "OK") : Task.CompletedTask;
    private Page? HostPage => Application.Current?.Windows.FirstOrDefault()?.Page;
}

public sealed class StoreInventoryItem : BindableObject
{
    private decimal _currentStock;
    private bool _isActive;
    private string _name;
    private string _category;
    private string _unit;
    private decimal _reorderLevel;
    private decimal _costPrice;

    public StoreInventoryItem(string name, string category, string unit, decimal stock, decimal reorder, decimal cost, bool active)
    {
        _name = name; _category = category; _unit = unit; _currentStock = stock; _reorderLevel = reorder; _costPrice = cost; _isActive = active;
    }
    public string Name { get => _name; private set { _name = value; OnPropertyChanged(); OnPropertyChanged(nameof(CostText)); } }
    public string Category { get => _category; private set { _category = value; OnPropertyChanged(); } }
    public string Unit { get => _unit; private set { _unit = value; OnPropertyChanged(); OnPropertyChanged(nameof(StockText)); OnPropertyChanged(nameof(ReorderText)); } }
    public decimal CurrentStock { get => _currentStock; private set { _currentStock = value; OnPropertyChanged(); OnPropertyChanged(nameof(StockText)); OnPropertyChanged(nameof(StockStatus)); OnPropertyChanged(nameof(StockStatusColor)); } }
    public decimal ReorderLevel { get => _reorderLevel; private set { _reorderLevel = value; OnPropertyChanged(); OnPropertyChanged(nameof(ReorderText)); OnPropertyChanged(nameof(StockStatus)); OnPropertyChanged(nameof(StockStatusColor)); } }
    public decimal CostPrice { get => _costPrice; private set { _costPrice = value; OnPropertyChanged(); OnPropertyChanged(nameof(CostText)); } }
    public bool IsActive { get => _isActive; set { _isActive = value; OnPropertyChanged(); } }
    public string StockText => $"{CurrentStock:0.###} {Unit}";
    public string ReorderText => $"{ReorderLevel:0.###} {Unit}";
    public string CostText => $"Cost: ₹{CostPrice:N2} / {Unit}";
    public string StockStatus => CurrentStock <= ReorderLevel ? "Low Stock" : "In Stock";
    public string StockStatusColor => CurrentStock <= ReorderLevel ? "#B45309" : "#15803D";
    public void ChangeStock(decimal amount) => CurrentStock += amount;
    public void UpdateDetails(string name, string category, string unit, decimal reorder, decimal cost)
    {
        Name = name; Category = category; Unit = unit; ReorderLevel = reorder; CostPrice = cost;
    }
}

public sealed record StoreStockMovement(string MovementType, string ItemName, decimal Quantity, DateTime CreatedAt, string Reference, string Notes);
