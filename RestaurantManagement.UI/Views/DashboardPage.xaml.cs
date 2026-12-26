using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using RestaurantManagement.UI.Services;
using RestaurantManagement.UI.Services.Api;
using RestaurantManagement.UI.Configuration;
using System.Text.Json;
using System.Globalization;
using System.Collections.ObjectModel;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.ViewModels;

namespace RestaurantManagement.UI.Views;

public partial class DashboardPage : ContentPage
{
    private double _lastWidth = -1;
    private double _lastHeight = -1;
    private bool _changingRestaurant;
    private readonly ApiClient _apiClient = new();
    private readonly StaffApiService _staffApi = new();
    private readonly ObservableCollection<StaffRecord> _staffMembers = new();
    private readonly ObservableCollection<SupportTicketRecord> _supportTickets = new();
    private readonly ObservableCollection<RolePermissionRecord> _rolePermissions = new();
    private List<RoleRecord> _roles = [];
    private RoleRecord? _selectedRole;
    private StaffRecord? _editingStaff;
    private string _selectedBillingCycle = "Monthly";
    private string? _currentSubscriptionPlanCode;
    private readonly Dictionary<string, int> _productIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _menuCategoryIds = new(StringComparer.OrdinalIgnoreCase);
    private int? _editingMenuProductId;
    private bool _menuItemIsActive = true;
    private readonly List<byte[]> _menuItemImageBytes = [];
    private string? _selectedMenuImagePath;
    private readonly Dictionary<string, int> _orderIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<TableDto> _tables = [];
    private readonly IDispatcherTimer _tableTimer;
    private readonly IDispatcherTimer _kotTimer;
    private readonly IDispatcherTimer _notificationTimer;
    private readonly ObservableCollection<NotificationItem> _notifications = new();
    private ReservationRecord? _editingReservation;

    public DashboardPage()
    {
        InitializeComponent();
        var vm = new DashboardViewModel();
        BindingContext = vm;
        vm.TableActionRequested = ExecuteTableActionAsync;
        vm.AddReservationRequested = OpenReservationPopupAsync;
        vm.NotificationRequested = ToggleNotificationPopupAsync;
        AttachViewModel(vm);
        _kotTimer = Dispatcher.CreateTimer();
        _kotTimer.Interval = TimeSpan.FromSeconds(15);
        _notificationTimer = Dispatcher.CreateTimer();
        _notificationTimer.Interval = TimeSpan.FromSeconds(20);
        _notificationTimer.Tick += async (_, _) => await RefreshNotificationsAsync(showErrors: false);
        NotificationsList.ItemsSource = _notifications;
        _kotTimer.Tick += async (_, _) =>
        {
            if (BindingContext is DashboardViewModel current &&
                current.SelectedSection.Equals("KOT", StringComparison.OrdinalIgnoreCase))
                await current.RefreshKitchenAsync(preserveLoadedPages: true);
        };
        StaffList.ItemsSource = _staffMembers;
        var isOwner = string.Equals(RestaurantSession.User?.Role, "Owner", StringComparison.OrdinalIgnoreCase);
        SettingsRolesTabButton.IsVisible = isOwner;
        SaveRestaurantProfileButton.IsVisible = isOwner;
        SupportTicketList.ItemsSource = _supportTickets;
        RolePermissionsList.ItemsSource = _rolePermissions;
        SupportPriorityPicker.ItemsSource = new[] { "Low", "Normal", "High", "Urgent" };
        SupportPriorityPicker.SelectedItem = "Normal";
        StaffRolePicker.ItemsSource = string.Equals(RestaurantSession.User?.Role, "Owner", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Staff", "Manager" }
            : new[] { "Staff" };
        StaffRolePicker.SelectedIndex = 0;
        ReservationStatusFilterPicker.ItemsSource = new[] { "All statuses", "Pending", "Confirmed", "Seated", "Completed", "Cancelled", "NoShow" };
        ReservationStatusFilterPicker.SelectedIndex = 0;
        ReservationFilterDatePicker.Date = DateTime.Today;
        Loaded += (_, _) =>
        {
            UpdateNavigationSelection(vm.SelectedSection);
            _ = LoadReservationsAsync(vm, showErrors: false);
            ConfigureRestaurantHeader();
            ConfigureResponsiveLayout(Width, Height);
            _ = RefreshNotificationsAsync(showErrors: false);
            _notificationTimer.Start();
            vm.RefreshTableTimers();
            _ = LoadOrdersAsync(vm);
            _ = LoadBillsAsync(vm);
            _ = LoadTableDashboardDataAsync(vm);
            _ = LoadProductsAsync(vm);
            // Subscription endpoints are intentionally called only when the user
            // opens Subscription from the menu (or presses its refresh button).
            _tableTimer?.Start();
            if (vm.SelectedSection.Equals("KOT", StringComparison.OrdinalIgnoreCase))
                _kotTimer.Start();
        };
        _tableTimer = Dispatcher.CreateTimer();
        _tableTimer.Interval = TimeSpan.FromSeconds(30);
        _tableTimer.Tick += async (_, _) =>
        {
            if (BindingContext is DashboardViewModel current)
            {
                current.RefreshTableTimers();
                await LoadTableDashboardDataAsync(current, showErrors: false);
                await LoadReservationsAsync(current, showErrors: false);
            }
        };
        Unloaded += (_, _) => { _tableTimer.Stop(); _kotTimer.Stop(); _notificationTimer.Stop(); };
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0 || height <= 0) return;
        if (Math.Abs(width - _lastWidth) < 1 && Math.Abs(height - _lastHeight) < 1) return;
        _lastWidth = width;
        _lastHeight = height;
        ConfigureResponsiveLayout(width, height);
    }

    private void ConfigureResponsiveLayout(double width, double height)
    {
        var compact = width < 900;
        var narrow = width < 520;
        ((Grid)FindByName("Sidebar")).IsVisible = !compact;
        ((ScrollView)FindByName("MobileNavigation")).IsVisible = compact;
        ((Grid)FindByName("RootLayout")).ColumnDefinitions[0].Width = compact ? new GridLength(0) : new GridLength(216);
        ((Label)FindByName("WelcomeLabel")).IsVisible = width >= 900;
        ((Border)FindByName("UserMenu")).IsVisible = false;

        ((Label)FindByName("ProfileName")).IsVisible = !narrow;
        ((Label)FindByName("ProfileRole")).IsVisible = !narrow;
        ((Border)FindByName("ProfilePanel")).Padding = narrow ? new Thickness(4, 3) : new Thickness(6, 4);
        ((Picker)FindByName("RestaurantPicker")).WidthRequest = narrow ? 112 : width < 900 ? 150 : 190;
        ((Label)FindByName("RestaurantHeaderName")).WidthRequest = narrow ? 100 : width < 900 ? 150 : 220;
        ((VerticalStackLayout)FindByName("MainContentStack")).Padding =
            narrow ? new Thickness(10) : compact ? new Thickness(12) : new Thickness(20);

        var statsGrid = (Grid)FindByName("StatsGrid");
        statsGrid.ColumnDefinitions.Clear();
        statsGrid.RowDefinitions.Clear();
        var statsColumns = width < 390 ? 1 : width < 650 ? 2 : 4;
        for (var i = 0; i < statsColumns; i++)
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (var i = 0; i < statsGrid.Children.Count; i++)
        {
            Grid.SetColumn((BindableObject)statsGrid.Children[i], i % statsColumns);
            Grid.SetRow((BindableObject)statsGrid.Children[i], i / statsColumns);
        }
        for (var row = 0; row < (int)Math.Ceiling(statsGrid.Children.Count / (double)statsColumns); row++)
            statsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        ConfigureResponsiveGrid((Grid)FindByName("AnalyticsGrid"), width < 760, 1.2);
        ConfigureSummaryGrid((Grid)FindByName("TableStatusGrid"), width < 390 ? 1 : width < 650 ? 2 : 4);
        ConfigureSummaryGrid((Grid)FindByName("FloorSummaryGrid"), width < 390 ? 1 : width < 650 ? 2 : 3);
        ConfigureResponsiveGrid((Grid)FindByName("BottomGrid"), width < 760, 1.25);

        if (FindByName("MenuDishesItemsLayout") is GridItemsLayout menuItemsLayout)
            menuItemsLayout.Span = width < 520 ? 1 : width < 900 ? 2 : 3;

        if (FindByName("MenuSearchFilterGrid") is Grid menuFilters)
        {
            var searchBorder = (BindableObject)FindByName("MenuSearchBorder");
            var addButton = (BindableObject)FindByName("MenuAddItemButton");
            var refreshButton = (BindableObject)FindByName("MenuRefreshButton");
            menuFilters.ColumnDefinitions.Clear();
            menuFilters.RowDefinitions.Clear();

            if (width < 620)
            {
                menuFilters.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                menuFilters.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                menuFilters.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                menuFilters.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetRow(searchBorder, 0); Grid.SetColumn(searchBorder, 0); Grid.SetColumnSpan(searchBorder, 2);
                Grid.SetRow(addButton, 1); Grid.SetColumn(addButton, 0); Grid.SetColumnSpan(addButton, 1);
                Grid.SetRow(refreshButton, 1); Grid.SetColumn(refreshButton, 1); Grid.SetColumnSpan(refreshButton, 1);
            }
            else
            {
                menuFilters.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                menuFilters.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                menuFilters.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                menuFilters.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetRow(searchBorder, 0); Grid.SetColumn(searchBorder, 0); Grid.SetColumnSpan(searchBorder, 1);
                Grid.SetRow(addButton, 0); Grid.SetColumn(addButton, 1); Grid.SetColumnSpan(addButton, 1);
                Grid.SetRow(refreshButton, 0); Grid.SetColumn(refreshButton, 2); Grid.SetColumnSpan(refreshButton, 1);
            }
        }

        var contentWidth = Math.Max(260, width - (compact ? 24 : 256));
        var columns = width < 650 ? 1 : width < 1050 ? 2 : 3;
        var cardWidth = Math.Max(220, (contentWidth - (columns - 1) * 12) / columns);
        ApplyResponsiveCardWidths(cardWidth);

        ConfigureMenuItemPopupLayout(width);
        SetPopupBounds("MenuItemPopupCard", width, height, 660);
        SetPopupBounds("ReservationPopupCard", width, height, 520);
        SetPopupBounds("ManagementPopupCard", width, height, 360);
        SetPopupBounds("NotificationPopup", width, height, 320);
        SetPopupBounds("UserMenu", width, height, 300);
        ConfigureTableOrderWorkspaceLayout(width);
        ConfigureSubscriptionLayout(width);
    }

    private void ConfigureSubscriptionLayout(double width)
    {
        if (FindByName("SubscriptionMainGrid") is not Grid mainGrid ||
            FindByName("SubscriptionPlansGrid") is not Grid plansGrid ||
            FindByName("SubscriptionDetailsCard") is not Border detailsCard ||
            FindByName("SubscriptionDetailsFieldsGrid") is not Grid detailsFields)
            return;

        var sideBySide = width >= 1180;
        mainGrid.ColumnDefinitions.Clear();
        mainGrid.RowDefinitions.Clear();
        if (sideBySide)
        {
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(2, GridUnitType.Star)));
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            Grid.SetColumn(detailsCard, 1);
            Grid.SetRow(detailsCard, 0);
            detailsCard.Margin = new Thickness(0);
        }
        else
        {
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            mainGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            mainGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetColumn(detailsCard, 0);
            Grid.SetRow(detailsCard, 1);
            detailsCard.Margin = new Thickness(0, 12, 0, 0);
        }

        // Keep plan cards in a 2x2 grid on desktop/tablet; stack one per row on mobile.
        var planColumns = width >= 768 ? 2 : 1;
        plansGrid.ColumnDefinitions.Clear();
        plansGrid.RowDefinitions.Clear();
        for (var column = 0; column < planColumns; column++)
            plansGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        for (var index = 0; index < plansGrid.Children.Count; index++)
        {
            Grid.SetRow((BindableObject)plansGrid.Children[index], index / planColumns);
            Grid.SetColumn((BindableObject)plansGrid.Children[index], index % planColumns);
        }

        var planRows = (int)Math.Ceiling(plansGrid.Children.Count / (double)planColumns);
        for (var row = 0; row < planRows; row++)
            plansGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        detailsFields.ColumnDefinitions.Clear();
        detailsFields.RowDefinitions.Clear();
        detailsFields.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        detailsFields.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (var row = 0; row < 5; row++)
            detailsFields.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var index = 0; index < detailsFields.Children.Count; index++)
        {
            var child = (BindableObject)detailsFields.Children[index];
            if (index == 8)
            {
                Grid.SetRow(child, 4);
                Grid.SetColumn(child, 0);
                Grid.SetColumnSpan(child, 2);
            }
            else
            {
                Grid.SetRow(child, index / 2);
                Grid.SetColumn(child, index % 2);
                Grid.SetColumnSpan(child, 1);
            }
        }
    }

    private void ConfigureTableOrderWorkspaceLayout(double width)
    {
        if (FindByName("TableOrderWorkspace") is not Grid workspace ||
            FindByName("TableCardsFlex") is not FlexLayout tableCards ||
            FindByName("TableOrderPanel") is not Border orderPanel) return;

        workspace.ColumnDefinitions.Clear();
        workspace.RowDefinitions.Clear();
        if (width >= 1100)
        {
            workspace.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            workspace.ColumnDefinitions.Add(new ColumnDefinition(orderPanel.IsVisible ? 390 : 0));
            workspace.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetColumn(tableCards, 0); Grid.SetRow(tableCards, 0);
            Grid.SetColumn(orderPanel, 1); Grid.SetRow(orderPanel, 0);
            orderPanel.WidthRequest = 380;
            orderPanel.Margin = new Thickness(10, 0, 0, 10);
        }
        else
        {
            workspace.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            workspace.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            workspace.RowDefinitions.Add(new RowDefinition(orderPanel.IsVisible ? GridLength.Auto : new GridLength(0)));
            Grid.SetColumn(tableCards, 0); Grid.SetRow(tableCards, 0);
            Grid.SetColumn(orderPanel, 0); Grid.SetRow(orderPanel, 1);
            orderPanel.WidthRequest = -1;
            orderPanel.Margin = new Thickness(0, 10, 0, 10);
        }
    }

    private void SetPopupBounds(string name, double viewportWidth, double viewportHeight, double maxWidth)
    {
        if (FindByName(name) is not Border popup) return;
        popup.WidthRequest = Math.Max(200, Math.Min(maxWidth, viewportWidth - 24));
        popup.MaximumHeightRequest = Math.Max(240, viewportHeight - 24);
    }

    private void ConfigureMenuItemPopupLayout(double width)
    {
        if (FindByName("MenuItemDetailsGrid") is not Grid detailsGrid) return;

        // Use one column on narrow windows and a predictable two-column
        // form on wider screens. Position named fields explicitly so layout
        // never depends on the order MAUI returns Grid.Children.
        var twoColumns = width >= 620;
        detailsGrid.ColumnDefinitions.Clear();
        detailsGrid.RowDefinitions.Clear();
        detailsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        if (twoColumns)
            detailsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        var fields = new[]
        {
            (Name: "MenuItemNameField", Row: 0, Column: 0),
            (Name: "MenuItemQuantityField", Row: 0, Column: 1),
            (Name: "MenuItemUnitField", Row: 1, Column: 0),
            (Name: "MenuItemPriceField", Row: 1, Column: 1)
        };

        var rowCount = twoColumns ? 2 : fields.Length;
        for (var row = 0; row < rowCount; row++)
            detailsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var index = 0; index < fields.Length; index++)
        {
            var field = fields[index];
            if (FindByName(field.Name) is not BindableObject element) continue;
            Grid.SetRow(element, twoColumns ? field.Row : index);
            Grid.SetColumn(element, twoColumns ? field.Column : 0);
            Grid.SetColumnSpan(element, 1);
        }

        detailsGrid.ColumnSpacing = twoColumns ? 12 : 0;
        detailsGrid.RowSpacing = 12;
    }

    private void ApplyResponsiveCardWidths(double cardWidth)
    {
        foreach (var flexName in new[]
        {
            "SelfServiceMenuFlexOne", "SelfServiceMenuFlexTwo", "SelfServiceMenuFlexThree"
        })
        {
            if (FindByName(flexName) is not FlexLayout flex) continue;
            foreach (var child in flex.Children)
                if (child is Border card && card.WidthRequest > 150)
                    card.WidthRequest = cardWidth;
        }
    }

    private static void ConfigureSummaryGrid(Grid grid, int columns)
    {
        grid.ColumnDefinitions.Clear();
        grid.RowDefinitions.Clear();
        for (var column = 0; column < columns; column++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        for (var i = 0; i < grid.Children.Count; i++)
        {
            Grid.SetColumn((BindableObject)grid.Children[i], i % columns);
            Grid.SetRow((BindableObject)grid.Children[i], i / columns);
        }

        var rows = (int)Math.Ceiling(grid.Children.Count / (double)columns);
        for (var row = 0; row < rows; row++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
    }

    private static void ConfigureResponsiveGrid(Grid grid, bool stacked, double weight)
    {
        grid.ColumnDefinitions.Clear();
        grid.RowDefinitions.Clear();
        if (stacked)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (var i = 0; i < grid.Children.Count; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetColumn((BindableObject)grid.Children[i], 0);
                Grid.SetRow((BindableObject)grid.Children[i], i);
            }
        }
        else
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(weight, GridUnitType.Star)));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var i = 0; i < grid.Children.Count; i++)
            {
                Grid.SetColumn((BindableObject)grid.Children[i], i);
                Grid.SetRow((BindableObject)grid.Children[i], 0);
            }
        }
    }

    private async Task LoadReportsAsync(DashboardViewModel vm, bool showErrors = false)
    {
        try
        {
            vm.SetReportLoadStatus("Loading live reports...");
            var (from, to) = vm.GetReportDateRange();
            var service = new AuthService();
            var summaryTask = service.GetReportsSummaryAsync(from, to);
            var paymentsTask = service.GetReportPaymentsAsync(from, to);
            var statusesTask = service.GetReportOrderStatusesAsync(from, to);
            var staffTask = service.GetReportStaffPerformanceAsync(from, to);
            await Task.WhenAll(summaryTask, paymentsTask, statusesTask, staffTask);
            vm.ApplyReportData(await summaryTask, await paymentsTask, await statusesTask, await staffTask);
        }
        catch (Exception ex)
        {
            vm.ApplyReportData(null, [], [], []);
            vm.SetReportLoadStatus("No report data available. Check API connection and SQL script.");
            if (showErrors) await DisplayAlertAsync("Reports unavailable", ex.Message, "OK");
        }
    }

    private async void RefreshReportsClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm)
            await LoadReportsAsync(vm, showErrors: true);
    }

    // Export handlers generate the selected live report and open the platform share sheet.
    private async void ExportReportsPdfClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        if (!IsReportDataReady(vm))
        {
            await DisplayAlertAsync("Reports not ready", "Refresh reports and wait for live data before exporting.", "OK");
            return;
        }
        try
        {
            await ReportExportService.SharePdfAsync(vm);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("PDF export failed", ex.Message, "OK");
        }
    }

    private async void ExportReportsExcelClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        if (!IsReportDataReady(vm))
        {
            await DisplayAlertAsync("Reports not ready", "Refresh reports and wait for live data before exporting.", "OK");
            return;
        }
        try
        {
            await ReportExportService.ShareExcelAsync(vm);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Excel export failed", ex.Message, "OK");
        }
    }

    private static bool IsReportDataReady(DashboardViewModel vm) =>
        !vm.ReportLoadStatus.StartsWith("Loading", StringComparison.OrdinalIgnoreCase) &&
        !vm.ReportLoadStatus.StartsWith("Unable", StringComparison.OrdinalIgnoreCase) &&
        !vm.ReportLoadStatus.Contains("not been loaded", StringComparison.OrdinalIgnoreCase);

    private void AttachViewModel(DashboardViewModel vm)
    {
        // StoreGodownView owns its own BindingContext for its inventory lists,
        // so its visibility must be controlled by the parent dashboard explicitly.
        StoreGodownHost.IsVisible = vm.IsStoreGodownSection;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DashboardViewModel.ReportPeriod) &&
                vm.SelectedSection.Equals("Reports", StringComparison.OrdinalIgnoreCase))
                _ = LoadReportsAsync(vm);
            if (e.PropertyName == nameof(DashboardViewModel.SelectedSection))
            {
                StoreGodownHost.IsVisible = vm.IsStoreGodownSection;
                UpdateNavigationSelection(vm.SelectedSection);
                if (vm.SelectedSection.Equals("KOT", StringComparison.OrdinalIgnoreCase))
                {
                    if (!_kotTimer.IsRunning) _kotTimer.Start();
                }
                else if (_kotTimer.IsRunning)
                    _kotTimer.Stop();

                if (vm.SelectedSection.Equals("Orders", StringComparison.OrdinalIgnoreCase))
                    _ = LoadOrdersAsync(vm);
                else if (vm.SelectedSection.Equals("Self Service", StringComparison.OrdinalIgnoreCase))
                {
                    _ = LoadProductsAsync(vm);
                    _ = LoadTableDashboardDataAsync(vm, showErrors: false);
                }
                else if (vm.SelectedSection.Equals("POS Billing", StringComparison.OrdinalIgnoreCase))
                    _ = LoadProductsAsync(vm);
                else if (vm.SelectedSection.Equals("Sales / Bills", StringComparison.OrdinalIgnoreCase))
                    _ = LoadBillsAsync(vm);
                else if (vm.SelectedSection.Equals("KOT", StringComparison.OrdinalIgnoreCase))
                    _ = vm.RefreshKitchenAsync();
                else if (vm.SelectedSection.Equals("Store / Godown", StringComparison.OrdinalIgnoreCase))
                    _ = StoreGodownModule.LoadAsync();
                else if (vm.SelectedSection.Equals("Subscription", StringComparison.OrdinalIgnoreCase))
                    _ = LoadSubscriptionDataAsync();
                else if (vm.SelectedSection.Equals("Reports", StringComparison.OrdinalIgnoreCase))
                    _ = LoadReportsAsync(vm);
                CloseTransientPopups();
                ConfigureResponsiveLayout(Width, Height);
            }
        };
    }

    private void CloseTransientPopups()
    {
        // A modal opened on one module must never remain over another module.
        foreach (var popupName in new[]
        {
            "UserMenu", "NotificationPopup", "MenuItemPopup",
            "ManagementPopup", "ReservationPopup"
        })
        {
            if (FindByName(popupName) is VisualElement popup)
                popup.IsVisible = false;
        }
    }

    private void ConfigureRestaurantHeader()
    {
        var restaurants = RestaurantSession.Restaurants;
        var selected = RestaurantSession.SelectedRestaurant ?? restaurants.FirstOrDefault();
        RestaurantHeaderName.Text = selected?.Name ?? "Restaurant";
        ProfileName.Text = RestaurantSession.User?.FullName ?? "User";
        ProfileRole.Text = selected?.Role ?? RestaurantSession.User?.Role ?? "Staff";
        _changingRestaurant = true;
        RestaurantPicker.IsVisible = restaurants.Count > 1;
        RestaurantPicker.ItemsSource = restaurants;
        RestaurantPicker.ItemDisplayBinding = new Binding(nameof(RestaurantInfo.Name));
        RestaurantPicker.SelectedItem = selected;
        _changingRestaurant = false;
    }

    private async void RestaurantPickerChanged(object? sender, EventArgs e)
    {
        if (_changingRestaurant || RestaurantPicker.SelectedItem is not RestaurantInfo selected ||
            selected.RestaurantId == RestaurantSession.SelectedRestaurant?.RestaurantId)
            return;

        try
        {
            RestaurantPicker.IsEnabled = false;
            await new AuthService().SelectRestaurantAsync(selected);
            RestaurantSession.Select(selected);
            RestaurantHeaderName.Text = selected.Name;
            ProfileRole.Text = selected.Role ?? RestaurantSession.User?.Role ?? "Staff";
            // Reset the view model so stale values from the previous restaurant are not retained.
            var refreshed = new DashboardViewModel();
            BindingContext = refreshed;
            AttachViewModel(refreshed);
            _productIds.Clear();
            _orderIds.Clear();
            _tables.Clear();
            _ = LoadOrdersAsync(refreshed);
            _ = LoadProductsAsync(refreshed);
            _ = LoadBillsAsync(refreshed);
            _ = LoadTableDashboardDataAsync(refreshed, showErrors: false);
            UpdateNavigationSelection(refreshed.SelectedSection);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Restaurant switch failed", ex.Message, "OK");
            _changingRestaurant = true;
            RestaurantPicker.SelectedItem = RestaurantSession.SelectedRestaurant;
            _changingRestaurant = false;
        }
        finally
        {
            RestaurantPicker.IsEnabled = true;
        }
    }

    private async void TableCardTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not Border { BindingContext: TableRecord table } || BindingContext is not DashboardViewModel vm) return;
        if (vm.SelectedTable is not null && vm.SelectedTable.Id != table.Id && vm.TableOrderCart.Count > 0)
        {
            var discard = await DisplayAlertAsync("Change table?", "The current table has unsent items. Clear them and switch to this table?", "Switch table", "Stay");
            if (!discard) return;
            vm.ClearTableOrderCart();
        }
        vm.SelectTable(table);
        vm.TableOrderSearchText = "";
        ConfigureTableOrderWorkspaceLayout(Width);
        await LoadProductsAsync(vm);
        if (vm.SelfServiceProducts.Count == 0)
            await DisplayAlertAsync("Menu unavailable", "Menu items could not be loaded. Please check the menu API and try again.", "OK");
    }

    private void CloseTableOrderPanelClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm)
        {
            vm.ClearTableOrderCart();
            vm.TableOrderSearchText = "";
            vm.IsTableOrderPanelVisible = false;
        }
        ConfigureTableOrderWorkspaceLayout(Width);
    }

    private void TableOrderSearchChanged(object? sender, TextChangedEventArgs e)
    {
        if (BindingContext is DashboardViewModel vm)
            vm.TableOrderSearchText = e.NewTextValue ?? "";
    }

    private void AddTableOrderItemClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: MenuProduct product } && BindingContext is DashboardViewModel vm)
            vm.AddTableOrderItem(product);
    }

    private void IncreaseTableOrderQuantityClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: CartLine line } && BindingContext is DashboardViewModel vm)
            vm.ChangeTableOrderQuantity(line, 1);
    }

    private void DecreaseTableOrderQuantityClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: CartLine line } && BindingContext is DashboardViewModel vm)
            vm.ChangeTableOrderQuantity(line, -1);
    }

    private void RemoveTableOrderItemClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: CartLine line } && BindingContext is DashboardViewModel vm)
            vm.RemoveTableOrderItem(line);
    }

    private void ClearTableOrderClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm) vm.ClearTableOrderCart();
    }

    private async void SendTableOrderToKotClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm || vm.SelectedTable is null) return;
        if (vm.TableOrderCart.Count == 0)
        {
            await DisplayAlertAsync("Empty order", "Please add at least one menu item before sending to KOT.", "OK");
            return;
        }
        try
        {
            var service = new OrdersPosApiService();
            if (_tables.Count == 0)
            {
                var rows = await service.GetTablesAsync();
                if (rows is not null) _tables.AddRange(rows);
            }
            var selectedName = vm.SelectedTable.Name;
            var table = _tables.FirstOrDefault(t => string.Equals(t.Name?.Trim(), selectedName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (table is null)
            {
                var digits = new string(selectedName.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out var selectedNumber))
                    table = _tables.FirstOrDefault(t => int.TryParse(new string((t.Name ?? "").Where(char.IsDigit).ToArray()), out var tableNumber) && tableNumber == selectedNumber);
            }
            if (table is null)
            {
                await DisplayAlertAsync("Table not linked", $"'{selectedName}' is not available in the restaurant's live table list. Refresh Floor & Tables and try again.", "OK");
                return;
            }
            var items = vm.TableOrderCart
                .Where(line => line.Quantity > 0 && _productIds.ContainsKey(line.ProductName))
                .Select(line => new PosCheckoutItem(_productIds[line.ProductName], line.Quantity, null)).ToList();
            if (items.Count == 0 || items.Count != vm.TableOrderCart.Count)
            {
                await DisplayAlertAsync("Menu item unavailable", "One or more selected menu items are no longer available. Refresh the menu and try again.", "OK");
                return;
            }
            var result = await service.CreateTableOrderAsync(table.TableId, items);
            vm.SetTableStatus(vm.SelectedTable, "Order Placed");
            vm.ClearTableOrderCart();
            vm.TableOrderSearchText = "";
            await LoadOrdersAsync(vm);
            await DisplayAlertAsync("Order sent to kitchen", $"Order {result?.OrderNumber} was saved successfully and sent to the KOT queue for {selectedName}. Payment remains unpaid; invoice can be generated separately using Billing.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Order not sent", ex.Message, "OK");
        }
    }

    private async void GenerateTableBillClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm || vm.SelectedTable is null) return;
        try
        {
            var service = new OrdersPosApiService();
            var tableRows = await service.GetTablesAsync();
            var table = tableRows?.FirstOrDefault(t => string.Equals(t.Name?.Trim(), vm.SelectedTable.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (table is null)
            {
                await DisplayAlertAsync("Table not found", "The selected table is not available in the live table list.", "OK");
                return;
            }

            var orders = await service.GetOrdersAsync();
            var order = orders?.Items
                .Where(o => o.TableId == table.TableId && !string.Equals(o.Status, "Completed", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefault();
            if (order is null)
            {
                await DisplayAlertAsync("No KOT order", "Send this table's order to KOT before generating its invoice.", "OK");
                return;
            }

            var existingBills = await service.GetBillsAsync();
            var existing = existingBills?.Items.FirstOrDefault(b => b.OrderId == order.OrderId && !string.Equals(b.Status, "Cancelled", StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                await DisplayAlertAsync("Invoice already generated", $"Invoice: {existing.InvoiceNumber}\nAmount: ₹{existing.Total:N2}\nStatus: {existing.Status}", "OK");
                return;
            }

            var invoice = await service.CreateInvoiceForOrderAsync(order.OrderId);
            await DisplayAlertAsync("Invoice generated", $"Invoice: {invoice?.InvoiceNumber}\nAmount: ₹{invoice?.Total:N2}\nStatus: Unpaid\n\nGive this invoice to the customer. Cashier can collect payment and close the table later.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Billing failed", ex.Message, "OK");
        }
    }

    private async void TableActionClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: TableRecord table })
            await ExecuteTableActionAsync(table.Id.ToString());
    }

    private async Task ExecuteTableActionAsync(string tableId)
    {
        if (BindingContext is not DashboardViewModel vm ||
            !int.TryParse(tableId, out var id))
            return;

        var table = vm.Tables.FirstOrDefault(item => item.Id == id);
        if (table is null)
        {
            await DisplayAlertAsync("Table not found", "Refresh the table dashboard and try again.", "OK");
            return;
        }

        var nextStatus = vm.GetNextTableStatus(table);
        try
        {
            var service = new OrdersPosApiService();
            await service.SendMenuRequestAsync<object>(
                HttpMethod.Put,
                $"api/v1/restaurant/tables/{table.Id}/status",
                new { Status = nextStatus });

            await LoadTableDashboardDataAsync(vm, showErrors: false);
            UiLog.Information("DashboardPage", "Table status updated successfully for table {TableId} to {Status}", table.Id, nextStatus);
        }
        catch (Exception ex)
        {
            UiLog.Error("DashboardPage", ex, "Failed to update table status for table {TableId}", table.Id);
            await DisplayAlertAsync("Table status not updated", ex.Message, "OK");
        }
    }

    private async void RefreshSelfServiceClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm) await LoadProductsAsync(vm);
    }

    private async void SelfServicePlaceOrderClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        if (vm.SelfServiceCart.Count == 0)
        {
            await DisplayAlertAsync("Empty order", "Add at least one menu item before placing the order.", "OK");
            return;
        }

        var selectedType = SelfServiceOrderTypePicker.SelectedItem?.ToString() ?? "Dine In";
        var orderType = selectedType.Equals("Dine In", StringComparison.OrdinalIgnoreCase) ? "DineIn" :
            selectedType.Equals("Delivery", StringComparison.OrdinalIgnoreCase) ? "Delivery" : "Takeaway";
        int? tableId = null;
        if (orderType == "DineIn")
        {
            var tableName = SelfServiceTableEntry.Text?.Trim() ?? "";
            var tableRows = await new OrdersPosApiService().GetTablesAsync() ?? [];
            var table = tableRows.FirstOrDefault(t => t.Name.Equals(tableName, StringComparison.OrdinalIgnoreCase));
            if (table is null)
            {
                var digits = new string(tableName.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out var number))
                    table = tableRows.FirstOrDefault(t => int.TryParse(new string(t.Name.Where(char.IsDigit).ToArray()), out var n) && n == number);
            }
            if (table is null)
            {
                await DisplayAlertAsync("Select a valid table", "For Dine In, enter an existing table name from Floor & Tables (for example, Table 04).", "OK");
                return;
            }
            tableId = table.TableId;
        }

        var items = vm.SelfServiceCart
            .Where(line => line.Quantity > 0 && _productIds.ContainsKey(line.ProductName))
            .Select(line => new PosCheckoutItem(_productIds[line.ProductName], line.Quantity, null)).ToList();
        if (items.Count == 0 || items.Count != vm.SelfServiceCart.Count)
        {
            await DisplayAlertAsync("Menu item unavailable", "Refresh the menu. One or more cart items are no longer available.", "OK");
            return;
        }

        try
        {
            var subtotal = vm.SelfServiceSubtotal;
            var tax = vm.SelfServiceTax;
            var service = new OrdersPosApiService();
            var result = await service.CheckoutAsync(new PosCheckoutRequest(
                "Walk-in Guest", orderType, tableId, 0m, tax, "Unpaid", 0m, items));
            if (result is null || result.OrderId <= 0)
                throw new InvalidOperationException("The API did not confirm that the order was saved.");

            vm.SelfServiceCart.Clear();
            vm.RefreshPosTotals();
            await LoadOrdersAsync(vm);
            await LoadTableDashboardDataAsync(vm, showErrors: false);
            await DisplayAlertAsync("Order sent to KOT",
                $"Order: {result.OrderNumber}\\nItems subtotal: ₹{subtotal:N2}\\nTax: ₹{tax:N2}\\nTotal: ₹{result.Total:N2}\\nStatus: {result.KotStatus}\\nSaved to restaurant database.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Order not placed", ex.Message, "OK");
        }
    }

    private async void AddOrderClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        await LoadProductsAsync(vm);
        if (vm.SelfServiceProducts.Count == 0)
        {
            await DisplayAlertAsync("Menu unavailable", "Products could not be loaded from the restaurant API.", "OK");
            return;
        }
        var names = vm.SelfServiceProducts.Select(x => x.Name).ToArray();
        var selected = await DisplayActionSheetAsync("Select order item", "Cancel", null, names);
        if (string.IsNullOrWhiteSpace(selected) || selected == "Cancel") return;
        var quantityText = await DisplayPromptAsync("Add order", "Quantity:", "Continue", "Cancel", "1", keyboard: Keyboard.Numeric);
        if (!int.TryParse(quantityText, out var quantity) || quantity < 1 || !_productIds.TryGetValue(selected, out var productId))
        {
            await DisplayAlertAsync("Invalid order", "Select a valid product and quantity.", "OK");
            return;
        }
        var service = new OrdersPosApiService();
        try
        {
            var result = await service.CheckoutAsync(new PosCheckoutRequest(
                "Walk-in Guest", "Takeaway", null, 0m, 0m, "Unpaid", 0m,
                [new PosCheckoutItem(productId, quantity, null)]));
            await LoadOrdersAsync(vm);
            await DisplayAlertAsync("Order saved", $"Order {result?.OrderNumber} was saved and sent to KOT.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Order not saved", ex.Message, "OK");
        }
    }

    private async void ViewOrderClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: OrderRecord order }) return;
        await DisplayAlertAsync(order.OrderNumber, $"Items: {order.ItemSummary}\nTable: {order.TableName}\nQuantity: {order.Quantity}\nStatus: {order.Status}\nCreated: {order.CreatedText}", "Close");
    }

    private async void EditOrderClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: OrderRecord order } || BindingContext is not DashboardViewModel vm) return;
        if (!_orderIds.TryGetValue(order.OrderNumber, out var orderId))
        {
            await DisplayAlertAsync("Order unavailable", "Refresh the Orders list and try again.", "OK");
            return;
        }
        await LoadProductsAsync(vm);
        var item = await DisplayPromptAsync("Edit order", "Enter product name(s), separated by commas:", "Continue", "Cancel", initialValue: string.Join(", ", order.ItemSummary.Split(", ", StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(" × ", StringSplitOptions.None)[0])));
        if (string.IsNullOrWhiteSpace(item)) return;
        var qtyText = await DisplayPromptAsync("Edit order", "Total quantity:", "Save", "Cancel", initialValue: Math.Max(1, order.Quantity).ToString(), keyboard: Keyboard.Numeric);
        if (!int.TryParse(qtyText, out var quantity) || quantity < 1)
        {
            await DisplayAlertAsync("Invalid quantity", "Please enter a quantity greater than zero.", "OK");
            return;
        }
        var selectedProducts = item.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (selectedProducts.Length == 0 || selectedProducts.Any(x => !_productIds.ContainsKey(x)))
        {
            await DisplayAlertAsync("Product not found", "Use product names from the restaurant menu, separated by commas.", "OK");
            return;
        }
        var lines = selectedProducts.Select((name, index) => new ReplaceOrderItem(
            _productIds[name], index == 0 ? quantity - selectedProducts.Length + 1 : 1, null)).ToList();
        if (lines.Any(x => x.Quantity < 1))
        {
            await DisplayAlertAsync("Invalid quantity", "Total quantity must be at least the number of selected products.", "OK");
            return;
        }
        try
        {
            await new OrdersPosApiService().ReplaceOrderItemsAsync(orderId, lines);
            await LoadOrdersAsync(vm);
            await DisplayAlertAsync("Order updated", "Order items and unpaid invoice totals were updated.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Order not updated", ex.Message, "OK");
        }
    }

    private async void DeleteOrderClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: OrderRecord order } || BindingContext is not DashboardViewModel vm) return;
        var confirm = await DisplayAlertAsync("Delete order", $"Delete {order.OrderNumber}?", "Delete", "Cancel");
        if (!confirm) return;
        if (!_orderIds.TryGetValue(order.OrderNumber, out var orderId))
        {
            await DisplayAlertAsync("Order unavailable", "Refresh the Orders list and try again.", "OK");
            return;
        }
        try
        {
            await new OrdersPosApiService().DeleteOrderAsync(orderId);
            await LoadOrdersAsync(vm);
        }
        catch (Exception ex) { await DisplayAlertAsync("Order not deleted", ex.Message, "OK"); }
    }

    private FloorRecord? _editingFloor;
    private TableRecord? _editingTable;
    private bool _editingFloorMode;

    private void DarkThemeClicked(object? sender, EventArgs e)
    {
        ThemeService.SetTheme(AppTheme.Dark);
        ((Border)FindByName("UserMenu")).IsVisible = false;
    }

    private void SystemThemeClicked(object? sender, EventArgs e)
    {
        ThemeService.SetTheme(AppTheme.Unspecified);
        ((Border)FindByName("UserMenu")).IsVisible = false;
    }

    private void ToggleUserMenu(object? sender, TappedEventArgs e)
    {
        var menu = (Border)FindByName("UserMenu");
        menu.IsVisible = !menu.IsVisible;
        ((Border)FindByName("NotificationPopup")).IsVisible = false;
    }

    private async void ToggleNotificationPopup(object? sender, EventArgs e)
        => await ToggleNotificationPopupAsync();

    private async Task ToggleNotificationPopupAsync()
    {
        var popup = (Border)FindByName("NotificationPopup");
        popup.IsVisible = !popup.IsVisible;
        ((Border)FindByName("UserMenu")).IsVisible = false;
        if (popup.IsVisible) await RefreshNotificationsAsync(showErrors: true);
    }

    private void CloseNotificationPopup(object? sender, EventArgs e) => ((Border)FindByName("NotificationPopup")).IsVisible = false;

    private async Task RefreshNotificationsAsync(bool showErrors)
    {
        try
        {
            var response = await _apiClient.GetAsync<NotificationListResponse>("api/v1/notifications?pageSize=50", authorized: true);
            _notifications.Clear();
            foreach (var item in response?.Items ?? [])
                _notifications.Add(item);
            var unread = Math.Max(0, response?.UnreadCount ?? 0);
            NotificationButton.Text = unread == 0 ? "🔔" : unread > 99 ? "🔔 99+" : $"🔔 {unread}";
            NotificationStatusLabel.Text = unread == 0
                ? "You're all caught up."
                : $"{unread} unread notification(s)";
        }
        catch (Exception ex)
        {
            NotificationStatusLabel.Text = showErrors ? $"Unable to load notifications: {ex.Message}" : "Notifications will retry automatically.";
        }
    }

    private async void MarkAllNotificationsReadClicked(object? sender, EventArgs e)
    {
        try
        {
            await _apiClient.PutAsync<object>("api/v1/notifications/read-all", authorized: true);
            await RefreshNotificationsAsync(showErrors: true);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Notifications", ex.Message, "OK");
        }
    }

    private async void OpenNotificationClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: NotificationItem item }) return;
        try
        {
            if (!item.IsRead)
                await _apiClient.PutAsync<object>($"api/v1/notifications/{item.NotificationId}/read", authorized: true);
            var section = item.RelatedEntityType switch
            {
                "Order" => "Orders",
                "KOT" => "KOT",
                "Reservation" => "Reservations",
                "Bill" => "Sales / Bills",
                "Inventory" => "Store / Godown",
                _ => "Dashboard"
            };
            if (BindingContext is DashboardViewModel vm)
                vm.NavigateCommand.Execute(section);
            ((Border)FindByName("NotificationPopup")).IsVisible = false;
            await RefreshNotificationsAsync(showErrors: false);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Notifications", ex.Message, "OK");
        }
    }
    private void MenuManagementMenuClicked(object? sender, EventArgs e) { ((DashboardViewModel)BindingContext).NavigateCommand.Execute("Menu Management"); ((Border)FindByName("UserMenu")).IsVisible = false; }
    private void MenuManagementMenuTapped(object? sender, TappedEventArgs e) => MenuManagementMenuClicked(sender, EventArgs.Empty);
    private void SettingsMenuClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm)
            vm.NavigateCommand.Execute("Settings");
        SelectSettingsTab("Staff");
        _ = LoadStaffAsync();
        ((Border)FindByName("UserMenu")).IsVisible = false;
    }
    private void SubscriptionMenuClicked(object? sender, EventArgs e) { ((DashboardViewModel)BindingContext).NavigateCommand.Execute("Subscription"); ((Border)FindByName("UserMenu")).IsVisible = false; }
    private void SettingsMenuTapped(object? sender, TappedEventArgs e) => SettingsMenuClicked(sender, EventArgs.Empty);

    private void SettingsStaffTabClicked(object? sender, EventArgs e)
    {
        SelectSettingsTab("Staff");
        _ = LoadStaffAsync();
    }
    private void SettingsRolesTabClicked(object? sender, EventArgs e) { SelectSettingsTab("Roles"); _ = LoadRolesAsync(); }
    private void SettingsAccountTabClicked(object? sender, EventArgs e) { SelectSettingsTab("Account"); _ = LoadAccountSettingsAsync(); }

    private void SelectSettingsTab(string selected)
    {
        var staff = selected == "Staff";
        var roles = selected == "Roles";
        var account = selected == "Account";

        ((VerticalStackLayout)FindByName("SettingsStaffContent")).IsVisible = staff;
        ((VerticalStackLayout)FindByName("SettingsRolesContent")).IsVisible = roles;
        ((VerticalStackLayout)FindByName("SettingsAccountContent")).IsVisible = account;

        SetSettingsTabButton((Button)FindByName("SettingsStaffTabButton"), staff);
        SetSettingsTabButton((Button)FindByName("SettingsRolesTabButton"), roles);
        SetSettingsTabButton((Button)FindByName("SettingsAccountTabButton"), account);
    }


    private async Task LoadStaffAsync()
    {
        StaffLoadStatus.Text = "Loading staff records...";
        try
        {
            var result = await _staffApi.GetStaffAsync();
            _staffMembers.Clear();
            foreach (var item in result?.Items ?? [])
                _staffMembers.Add(item);
            StaffLoadStatus.Text = _staffMembers.Count == 0
                ? "No staff records found for this restaurant."
                : $"Showing {_staffMembers.Count} staff member(s).";
        }
        catch (Exception ex)
        {
            _staffMembers.Clear();
            StaffLoadStatus.Text = $"Unable to load staff: {ex.Message}";
        }
    }

    private void RefreshStaffClicked(object? sender, EventArgs e) => _ = LoadStaffAsync();

    private void AddStaffClicked(object? sender, EventArgs e)
    {
        _editingStaff = null;
        StaffEditorTitle.Text = "Add Staff";
        StaffNameEntry.Text = string.Empty;
        StaffEmailEntry.Text = string.Empty;
        StaffMobileEntry.Text = string.Empty;
        StaffPasswordEntry.Text = string.Empty;
        StaffPasswordContainer.IsVisible = true;
        StaffRolePicker.SelectedItem = "Staff";
        StaffActiveSwitch.IsToggled = true;
        StaffEditorPanel.IsVisible = true;
    }

    private void EditStaffClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not StaffRecord staff) return;
        _editingStaff = staff;
        StaffEditorTitle.Text = "Edit Staff";
        StaffNameEntry.Text = staff.FullName;
        StaffEmailEntry.Text = staff.Email;
        StaffMobileEntry.Text = staff.MobileNumber;
        StaffPasswordEntry.Text = string.Empty;
        StaffPasswordContainer.IsVisible = false;
        StaffRolePicker.SelectedItem = staff.Role;
        StaffActiveSwitch.IsToggled = staff.IsActive;
        StaffEditorPanel.IsVisible = true;
    }

    private void CancelStaffClicked(object? sender, EventArgs e) => StaffEditorPanel.IsVisible = false;

    private async void SaveStaffClicked(object? sender, EventArgs e)
    {
        var fullName = StaffNameEntry.Text?.Trim() ?? string.Empty;
        var email = StaffEmailEntry.Text?.Trim() ?? string.Empty;
        var mobile = StaffMobileEntry.Text?.Trim() ?? string.Empty;
        var role = StaffRolePicker.SelectedItem?.ToString() ?? "Staff";
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(mobile))
        {
            await DisplayAlertAsync("Validation", "Full name, email and mobile number are required.", "OK");
            return;
        }

        try
        {
            if (_editingStaff is null)
            {
                var password = StaffPasswordEntry.Text ?? string.Empty;
                if (!IsStrongStaffPassword(password))
                {
                    await DisplayAlertAsync("Validation", "Password must contain at least 8 characters with uppercase, lowercase, number and symbol.", "OK");
                    return;
                }
                await _staffApi.CreateStaffAsync(new StaffCreateRequest(fullName, email, mobile, password, role));
            }
            else
            {
                await _staffApi.UpdateStaffAsync(_editingStaff.UserId,
                    new StaffUpdateRequest(fullName, email, mobile, role, StaffActiveSwitch.IsToggled));
            }

            StaffEditorPanel.IsVisible = false;
            await LoadStaffAsync();
            await DisplayAlertAsync("Success", _editingStaff is null ? "Staff member added." : "Staff member updated.", "OK");
            _editingStaff = null;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Staff Management", ex.Message, "OK");
        }
    }

    private async void ToggleStaffStatusClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not StaffRecord staff) return;
        var newStatus = !staff.IsActive;
        var action = newStatus ? "activate" : "deactivate";
        if (!await DisplayAlertAsync("Confirm status", $"Do you want to {action} {staff.FullName}?", "Yes", "Cancel")) return;
        try
        {
            await _staffApi.UpdateStaffAsync(staff.UserId,
                new StaffUpdateRequest(staff.FullName, staff.Email, staff.MobileNumber, staff.Role, newStatus));
            await LoadStaffAsync();
        }
        catch (Exception ex) { await DisplayAlertAsync("Staff Management", ex.Message, "OK"); }
    }

    private async void DeleteStaffClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not StaffRecord staff) return;
        if (!await DisplayAlertAsync("Remove staff", $"Remove {staff.FullName} from this restaurant?", "Remove", "Cancel")) return;
        try
        {
            await _staffApi.DeleteStaffAsync(staff.UserId);
            await LoadStaffAsync();
        }
        catch (Exception ex) { await DisplayAlertAsync("Staff Management", ex.Message, "OK"); }
    }

    private static bool IsStrongStaffPassword(string value) =>
        value.Length >= 8 && value.Any(char.IsUpper) && value.Any(char.IsLower) &&
        value.Any(char.IsDigit) && value.Any(c => !char.IsLetterOrDigit(c));

    private static void SetSettingsTabButton(Button button, bool selected)
    {
        button.BackgroundColor = Color.FromArgb(selected ? "#2563EB" : "#E8EEFF");
        button.TextColor = Color.FromArgb(selected ? "#FFFFFF" : "#1E3A8A");
        button.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
    }

    private async Task LoadAccountSettingsAsync()
    {
        AccountSettingsStatus.Text="Loading account settings...";
        try {
            var data=await _apiClient.GetAsync<AccountSettingsEnvelope>(AppConfig.Routes.AccountSettings,authorized:true);
            var r=data?.Restaurant;
            if(r!=null){AccountRestaurantNameEntry.Text=r.RestaurantName;AccountEmailEntry.Text=r.Email;AccountPhoneEntry.Text=r.PhoneNumber;AccountAddressEntry.Text=r.AddressLine1;AccountCityEntry.Text=r.City;AccountStateEntry.Text=r.State;AccountPostalEntry.Text=r.PostalCode;AccountCountryEntry.Text=r.Country;AccountTimeZoneEntry.Text=r.TimeZoneId;AccountPreferenceTimeZoneEntry.Text=r.TimeZoneId;}
            var json=data?.Preferences?.FirstOrDefault(v=>v.SettingKey=="AccountPreferences")?.SettingValue;
            if(!string.IsNullOrWhiteSpace(json)){using var doc=JsonDocument.Parse(json);var root=doc.RootElement;AccountCurrencyEntry.Text=root.TryGetProperty("currency",out var cur)?cur.GetString():"INR";AccountPreferenceTimeZoneEntry.Text=root.TryGetProperty("timeZoneId",out var tz)?tz.GetString():AccountTimeZoneEntry.Text;AccountEmailNotificationsSwitch.IsToggled=!root.TryGetProperty("emailNotifications",out var em)||em.GetBoolean();AccountOrderAlertsSwitch.IsToggled=!root.TryGetProperty("orderAlerts",out var oa)||oa.GetBoolean();}
            else AccountCurrencyEntry.Text="INR";
            AccountSettingsStatus.Text="Account settings loaded.";
        } catch(Exception ex){AccountSettingsStatus.Text=ex.Message;}
    }
    private void RefreshAccountSettingsClicked(object? sender,EventArgs e)=>_ = LoadAccountSettingsAsync();
    private async void SaveRestaurantProfileClicked(object? sender,EventArgs e)
    {
        try {
            if(string.IsNullOrWhiteSpace(AccountRestaurantNameEntry.Text)){await DisplayAlertAsync("Account Settings","Restaurant name is required.","OK");return;}
            await _apiClient.PutAsync<JsonElement>(AppConfig.Routes.AccountRestaurant,new {RestaurantName=AccountRestaurantNameEntry.Text.Trim(),Email=AccountEmailEntry.Text?.Trim(),PhoneNumber=AccountPhoneEntry.Text?.Trim(),AddressLine1=AccountAddressEntry.Text?.Trim(),City=AccountCityEntry.Text?.Trim(),State=AccountStateEntry.Text?.Trim(),PostalCode=AccountPostalEntry.Text?.Trim(),Country=AccountCountryEntry.Text?.Trim(),TimeZoneId=AccountTimeZoneEntry.Text?.Trim()},authorized:true);
            AccountSettingsStatus.Text="Restaurant profile saved."; ConfigureRestaurantHeader(); await DisplayAlertAsync("Success","Restaurant profile updated.","OK");
        } catch(Exception ex){await DisplayAlertAsync("Account Settings",ex.Message,"OK");}
    }
    private async void SaveAccountPreferencesClicked(object? sender,EventArgs e)
    {
        try {
            await _apiClient.PutAsync<JsonElement>(AppConfig.Routes.AccountPreferences,new {Currency=AccountCurrencyEntry.Text?.Trim(),TimeZoneId=AccountPreferenceTimeZoneEntry.Text?.Trim(),EmailNotifications=AccountEmailNotificationsSwitch.IsToggled,OrderAlerts=AccountOrderAlertsSwitch.IsToggled},authorized:true);
            AccountSettingsStatus.Text="Business preferences saved."; await DisplayAlertAsync("Success","Business preferences saved.","OK");
        } catch(Exception ex){await DisplayAlertAsync("Account Settings",ex.Message,"OK");}
    }
    private async Task LoadSupportTicketsAsync()
    {
        SupportTicketStatusLabel.Text="Loading tickets...";
        try {var page=await _apiClient.GetAsync<SupportTicketPage>(AppConfig.Routes.SupportTickets+"?pageNumber=1&pageSize=50",authorized:true);_supportTickets.Clear();foreach(var t in page?.Items??[])_supportTickets.Add(t);SupportTicketStatusLabel.Text=_supportTickets.Count==0?"No support tickets found.":$"Showing {_supportTickets.Count} ticket(s).";}
        catch(Exception ex){SupportTicketStatusLabel.Text=ex.Message;}
    }
    private void RefreshSupportTicketsClicked(object? sender,EventArgs e)=>_ = LoadSupportTicketsAsync();
    private async void SubmitSupportTicketClicked(object? sender,EventArgs e)
    {
        try {
            if(string.IsNullOrWhiteSpace(SupportSubjectEntry.Text)||string.IsNullOrWhiteSpace(SupportMessageEditor.Text)){await DisplayAlertAsync("Help & Support","Enter a subject and describe your issue.","OK");return;}
            await _apiClient.PostAsync<JsonElement>(AppConfig.Routes.SupportTickets,new {Subject=SupportSubjectEntry.Text.Trim(),Message=SupportMessageEditor.Text.Trim(),Priority=SupportPriorityPicker.SelectedItem?.ToString()??"Normal"},authorized:true);
            SupportSubjectEntry.Text="";SupportMessageEditor.Text="";SupportPriorityPicker.SelectedItem="Normal";await LoadSupportTicketsAsync();await DisplayAlertAsync("Success","Support ticket submitted.","OK");
        } catch(Exception ex){await DisplayAlertAsync("Help & Support",ex.Message,"OK");}
    }
    private async void UpdateSupportTicketStatusClicked(object? sender,EventArgs e)
    {
        if(sender is not Button b||b.CommandParameter is not SupportTicketRecord t)return;
        var next=t.Status.Equals("Closed",StringComparison.OrdinalIgnoreCase)?"Open":"Closed";
        if(!await DisplayAlertAsync("Support Ticket",$"Change ticket #{t.SupportTicketId} to {next}?","Confirm","Cancel"))return;
        try{await _apiClient.PutAsync<JsonElement>(string.Format(AppConfig.Routes.SupportTicketStatus,t.SupportTicketId),new {Status=next},authorized:true);await LoadSupportTicketsAsync();}
        catch(Exception ex){await DisplayAlertAsync("Help & Support",ex.Message,"OK");}
    }
    private async Task LoadRolesAsync()
    {
        RolePermissionStatus.Text="Loading roles...";
        try{_roles=await _apiClient.GetAsync<List<RoleRecord>>(AppConfig.Routes.Roles,authorized:true)??[];SettingsRolePicker.ItemsSource=_roles.Select(r=>r.RoleName).ToList();if(_roles.Count>0){var i=_selectedRole==null?0:_roles.FindIndex(r=>r.RoleId==_selectedRole.RoleId);SettingsRolePicker.SelectedIndex=i>=0?i:0;}else{_rolePermissions.Clear();RolePermissionStatus.Text="No roles available.";}}
        catch(Exception ex){RolePermissionStatus.Text=ex.Message;}
    }
    private void RefreshRolesClicked(object? sender,EventArgs e)=>_ = LoadRolesAsync();
    private async void SettingsRoleChanged(object? sender,EventArgs e)
    {
        if(SettingsRolePicker.SelectedIndex<0||SettingsRolePicker.SelectedIndex>=_roles.Count)return;
        _selectedRole=_roles[SettingsRolePicker.SelectedIndex];RoleDescriptionLabel.Text=_selectedRole.Description??(_selectedRole.IsSystemRole?"Built-in system role":"Custom restaurant role");
        SaveRolePermissionsButton.IsEnabled=!_selectedRole.IsSystemRole;
        try{var rows=await _apiClient.GetAsync<List<RolePermissionRecord>>(string.Format(AppConfig.Routes.RolePermissions,_selectedRole.RoleId),authorized:true);_rolePermissions.Clear();foreach(var row in rows??[])_rolePermissions.Add(row);RolePermissionStatus.Text=_selectedRole.IsSystemRole?"Built-in role permissions are read-only.":"Select permissions and save.";}
        catch(Exception ex){RolePermissionStatus.Text=ex.Message;}
    }
    private async void CreateCustomRoleClicked(object? sender,EventArgs e)
    {
        try{if(string.IsNullOrWhiteSpace(CustomRoleNameEntry.Text)){await DisplayAlertAsync("Roles & Permissions","Enter a role name.","OK");return;}await _apiClient.PostAsync<JsonElement>(AppConfig.Routes.Roles,new {RoleName=CustomRoleNameEntry.Text.Trim(),Description=CustomRoleDescriptionEntry.Text?.Trim()},authorized:true);CustomRoleNameEntry.Text="";CustomRoleDescriptionEntry.Text="";await LoadRolesAsync();await DisplayAlertAsync("Success","Custom role created.","OK");}
        catch(Exception ex){await DisplayAlertAsync("Roles & Permissions",ex.Message,"OK");}
    }
    private async void SaveRolePermissionsClicked(object? sender,EventArgs e)
    {
        if(_selectedRole==null||_selectedRole.IsSystemRole)return;
        try{var ids=_rolePermissions.Where(p=>p.IsGranted).Select(p=>p.PermissionId).ToArray();await _apiClient.PutAsync<JsonElement>(string.Format(AppConfig.Routes.RolePermissions,_selectedRole.RoleId),new {PermissionIds=ids},authorized:true);RolePermissionStatus.Text="Permissions saved.";await DisplayAlertAsync("Success","Role permissions saved.","OK");}
        catch(Exception ex){await DisplayAlertAsync("Roles & Permissions",ex.Message,"OK");}
    }

    private async void ChangePasswordMenuClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(nameof(ChangePasswordPage));
        }
        catch (Exception ex)
        {
            ToastService.Error($"Unable to open change password: {ex.Message}");
        }
    }
    private void SubscriptionMenuTapped(object? sender, TappedEventArgs e) => SubscriptionMenuClicked(sender, EventArgs.Empty);
    private void LogoutMenuTapped(object? sender, TappedEventArgs e) => LogoutMenuClicked(sender, EventArgs.Empty);
    private async void SubscriptionPlanClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not string planCode)
            return;

        if (string.Equals(planCode, _currentSubscriptionPlanCode, StringComparison.OrdinalIgnoreCase))
            return;

        var confirmed = await DisplayAlertAsync(
            "Confirm subscription",
            $"Activate {button.Text.Replace("Choose ", string.Empty)} using the {_selectedBillingCycle} billing cycle? No online payment will be collected in this phase.",
            "Confirm", "Cancel");
        if (!confirmed) return;

        try
        {
            var response = await _apiClient.PostResponseAsync<JsonElement>(
                AppConfig.Routes.SelectSubscription,
                new { planCode, billingCycle = _selectedBillingCycle },
                authorized: true);
            await DisplayAlertAsync("Subscription updated",
                response.Message ?? "Your subscription has been saved successfully.", "OK");
            await LoadSubscriptionDataAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Subscription not saved", ex.Message, "OK");
        }
    }

    private async void RefreshSubscriptionClicked(object? sender, EventArgs e)
    {
        if (RefreshSubscriptionButton is null || !RefreshSubscriptionButton.IsEnabled)
            return;

        RefreshSubscriptionButton.IsEnabled = false;
        RefreshSubscriptionButton.Text = "…";
        try
        {
            await LoadSubscriptionDataAsync();
        }
        finally
        {
            RefreshSubscriptionButton.Text = "⟳";
            RefreshSubscriptionButton.IsEnabled = true;
        }
    }

    private void BillingCycleChanged(object? sender, EventArgs e)
    {
        if (BillingCyclePicker.SelectedItem is string cycle)
        {
            _selectedBillingCycle = cycle;
            _ = LoadSubscriptionPlansAsync();
        }
    }

    private async Task LoadSubscriptionDataAsync()
    {
        if (SubscriptionPlansGrid is null)
            return;

        // Prices are displayed using the monthly rate; billing-cycle selection is hidden.

        CurrentSubscriptionPlanLabel.Text = "Loading subscription...";
        SubscriptionHistoryLayout.Children.Clear();
        SubscriptionHistoryLayout.Children.Add(new Label { Text = "Loading subscription history...", FontSize = 12 });

        await LoadSubscriptionPlansAsync();

        try
        {
            var current = await _apiClient.GetAsync<SubscriptionCurrentDto>(
                AppConfig.Routes.CurrentSubscription, authorized: true);

            if (current is null)
            {
                _currentSubscriptionPlanCode = null;
                SetCurrentSubscriptionEmpty();
            }
            else
            {
                _currentSubscriptionPlanCode = current.PlanCode;
                var restaurantName = RestaurantSession.SelectedRestaurant?.Name
                    ?? $"Restaurant #{current.RestaurantId}";
                CurrentSubscriptionPlanLabel.Text = current.PlanName ?? current.PlanCode;
                CurrentSubscriptionStatusLabel.Text = current.Status;
                CurrentSubscriptionAmountLabel.Text = $"₹{current.Amount:N0}";
                CurrentSubscriptionRestaurantLabel.Text = restaurantName;
                CurrentSubscriptionIdLabel.Text = current.SubscriptionId.ToString();
                CurrentSubscriptionStartLabel.Text = current.StartsDate.ToLocalTime().ToString("dd MMM yyyy");
                CurrentSubscriptionEndLabel.Text = current.EndDate.ToLocalTime().ToString("dd MMM yyyy");
                CurrentSubscriptionCycleLabel.Text = current.BillingCycle;
                CurrentSubscriptionCreatedLabel.Text = current.CreatedDate.ToLocalTime().ToString("dd MMM yyyy");

                SubscriptionDetailPlanLabel.Text = current.PlanName ?? current.PlanCode;
                SubscriptionDetailCodeLabel.Text = current.PlanCode;
                SubscriptionDetailAmountLabel.Text = $"₹{current.Amount:N2}";
                SubscriptionDetailCycleLabel.Text = current.BillingCycle;
                SubscriptionDetailStartLabel.Text = current.StartsDate.ToLocalTime().ToString("dd MMM yyyy");
                SubscriptionDetailEndLabel.Text = current.EndDate.ToLocalTime().ToString("dd MMM yyyy");
                SubscriptionDetailStatusLabel.Text = current.Status;
                SubscriptionDetailCreatedLabel.Text = current.CreatedDate.ToLocalTime().ToString("dd MMM yyyy");
                SubscriptionDetailRestaurantLabel.Text = restaurantName;
            }

            await LoadSubscriptionHistoryAsync();
            await LoadSubscriptionPlansAsync();
        }
        catch (Exception ex)
        {
            SetCurrentSubscriptionEmpty($"Unable to load subscription: {ex.Message}");
            SubscriptionHistoryLayout.Children.Clear();
            SubscriptionHistoryLayout.Children.Add(new Label
            {
                Text = "Subscription information could not be loaded. Please check the API and database setup.",
                FontSize = 12,
                TextColor = Color.FromArgb("#B45309")
            });
        }
    }

    private void SetCurrentSubscriptionEmpty(string message = "No subscription record was found for this restaurant.")
    {
        _currentSubscriptionPlanCode = null;
        CurrentSubscriptionPlanLabel.Text = message;
        CurrentSubscriptionStatusLabel.Text = "Not available";
        CurrentSubscriptionAmountLabel.Text = "—";
        CurrentSubscriptionRestaurantLabel.Text = RestaurantSession.SelectedRestaurant?.Name ?? "Selected restaurant";
        CurrentSubscriptionIdLabel.Text = "—";
        CurrentSubscriptionStartLabel.Text = "—";
        CurrentSubscriptionEndLabel.Text = "—";
        CurrentSubscriptionCycleLabel.Text = "—";
        CurrentSubscriptionCreatedLabel.Text = "—";

        SubscriptionDetailPlanLabel.Text = "—";
        SubscriptionDetailCodeLabel.Text = "—";
        SubscriptionDetailAmountLabel.Text = "—";
        SubscriptionDetailCycleLabel.Text = "—";
        SubscriptionDetailStartLabel.Text = "—";
        SubscriptionDetailEndLabel.Text = "—";
        SubscriptionDetailStatusLabel.Text = "—";
        SubscriptionDetailCreatedLabel.Text = "—";
        SubscriptionDetailRestaurantLabel.Text = RestaurantSession.SelectedRestaurant?.Name ?? "—";
    }

    private async Task LoadSubscriptionHistoryAsync()
    {
        try
        {
            var history = await _apiClient.GetAsync<List<SubscriptionHistoryDto>>(
                AppConfig.Routes.SubscriptionHistory, authorized: true);
            SubscriptionHistoryLayout.Children.Clear();

            if (history is null || history.Count == 0)
            {
                SubscriptionHistoryLayout.Children.Add(new Label
                {
                    Text = "No previous subscription records are available.",
                    FontSize = 12,
                    TextColor = Color.FromArgb("#64748B")
                });
                return;
            }

            var header = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(1.2, GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(1, GridUnitType.Star))
                },
                Padding = new Thickness(10, 8),
                BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                    ? Color.FromArgb("#1A2B4A") : Color.FromArgb("#EEF2FF")
            };
            AddHistoryCell(header, "Plan", 0, true);
            AddHistoryCell(header, "Amount", 1, true);
            AddHistoryCell(header, "Cycle", 2, true);
            AddHistoryCell(header, "Period", 3, true);
            AddHistoryCell(header, "Status", 4, true);
            SubscriptionHistoryLayout.Children.Add(header);

            foreach (var item in history)
            {
                var row = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(new GridLength(1.2, GridUnitType.Star)),
                        new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
                        new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
                        new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
                        new ColumnDefinition(new GridLength(1, GridUnitType.Star))
                    },
                    Padding = new Thickness(10, 9)
                };
                AddHistoryCell(row, item.PlanName ?? item.PlanCode, 0);
                AddHistoryCell(row, $"₹{item.Amount:N0}", 1);
                AddHistoryCell(row, item.BillingCycle, 2);
                AddHistoryCell(row,
                    $"{item.StartsDate.ToLocalTime():dd MMM yy} - {item.EndDate.ToLocalTime():dd MMM yy}", 3);
                AddHistoryCell(row, item.Status, 4);
                SubscriptionHistoryLayout.Children.Add(row);
                SubscriptionHistoryLayout.Children.Add(new BoxView
                {
                    HeightRequest = 1,
                    BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#263A5E") : Color.FromArgb("#E2E8F0")
                });
            }
        }
        catch (Exception ex)
        {
            SubscriptionHistoryLayout.Children.Clear();
            SubscriptionHistoryLayout.Children.Add(new Label
            {
                Text = $"Unable to load subscription history: {ex.Message}",
                FontSize = 12,
                TextColor = Color.FromArgb("#B45309")
            });
        }
    }

    private static void AddHistoryCell(Grid row, string value, int column, bool isHeader = false)
    {
        row.Children.Add(new Label
        {
            Text = value,
            FontSize = isHeader ? 11 : 12,
            FontAttributes = isHeader ? FontAttributes.Bold : FontAttributes.None,
            LineBreakMode = LineBreakMode.WordWrap,
            TextColor = isHeader
                ? Color.FromArgb("#2563EB")
                : Application.Current?.RequestedTheme == AppTheme.Dark
                    ? Color.FromArgb("#DCE6F5") : Color.FromArgb("#334155"),
            VerticalTextAlignment = TextAlignment.Center
        });
        Grid.SetColumn((BindableObject)row.Children[^1], column);
    }

    private async Task LoadSubscriptionPlansAsync()
    {
        try
        {
            var plans = await _apiClient.GetAsync<List<SubscriptionPlanDto>>(
                AppConfig.Routes.SubscriptionPlans);
            SubscriptionPlansGrid.Children.Clear();
            SubscriptionPlansGrid.RowDefinitions.Clear();

            // The subscription page intentionally shows only the four public plans.
            var planOrder = new[] { "FREE", "BASIC", "PRO", "BUSINESS" };
            var availablePlans = (plans ?? [])
                .Where(plan => planOrder.Contains(plan.PlanCode, StringComparer.OrdinalIgnoreCase))
                .OrderBy(plan => Array.FindIndex(planOrder,
                    code => code.Equals(plan.PlanCode, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (availablePlans.Count == 0)
            {
                SubscriptionPlansGrid.Children.Add(new Label
                {
                    Text = "No subscription plans are currently available.",
                    FontSize = 13,
                    TextColor = Color.FromArgb("#64748B")
                });
                return;
            }

            const int columns = 2;
            for (var row = 0; row < (int)Math.Ceiling(availablePlans.Count / (double)columns); row++)
                SubscriptionPlansGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            for (var index = 0; index < availablePlans.Count; index++)
            {
                var plan = availablePlans[index];
                var price = plan.MonthlyPrice;
                var planName = string.IsNullOrWhiteSpace(plan.PlanName) ? plan.PlanCode : plan.PlanName;
                var isCurrent = string.Equals(plan.PlanCode, _currentSubscriptionPlanCode, StringComparison.OrdinalIgnoreCase);
                var features = ParseSubscriptionFeatures(plan.FeaturesJson);

                var heading = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 6 };
                heading.Children.Add(new Label
                {
                    Text = planName,
                    FontSize = 18,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#2563EB"),
                    VerticalTextAlignment = TextAlignment.Center
                });
                if (isCurrent)
                {
                    var activeBadge = new Border
                    {
                        BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                            ? Color.FromArgb("#183326") : Color.FromArgb("#EAF7EF"),
                        StrokeThickness = 0,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                        Padding = new Thickness(8, 4),
                        Content = new Label
                        {
                            Text = "✓ Active",
                            FontSize = 10,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#15803D"),
                            VerticalTextAlignment = TextAlignment.Center
                        },
                        VerticalOptions = LayoutOptions.Center
                    };
                    heading.Children.Add(activeBadge);
                    Grid.SetColumn(activeBadge, 1);
                }

                var content = new VerticalStackLayout { Spacing = 9 };
                content.Children.Add(heading);
                content.Children.Add(new Label
                {
                    Text = plan.PlanCode.Equals("FREE", StringComparison.OrdinalIgnoreCase)
                        ? "Free"
                        : $"₹{price:N0} / month",
                    FontSize = 27,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#F1F5F9") : Color.FromArgb("#0F1F45")
                });
                if (plan.PlanCode.Equals("FREE", StringComparison.OrdinalIgnoreCase) && plan.TrialDays > 0)
                    content.Children.Add(new Label
                    {
                        Text = $"{plan.TrialDays}-day trial",
                        FontSize = 11,
                        TextColor = Color.FromArgb("#718096")
                    });
                if (!string.IsNullOrWhiteSpace(plan.Description))
                    content.Children.Add(new Label
                    {
                        Text = plan.Description,
                        FontSize = 11,
                        LineBreakMode = LineBreakMode.WordWrap,
                        TextColor = Color.FromArgb("#64748B")
                    });

                content.Children.Add(new BoxView
                {
                    HeightRequest = 1,
                    BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#34445F") : Color.FromArgb("#E2E8F0")
                });

                foreach (var feature in features)
                    content.Children.Add(new Label
                    {
                        Text = $"✓  {feature}",
                        FontSize = 11,
                        LineBreakMode = LineBreakMode.WordWrap,
                        TextColor = Application.Current?.RequestedTheme == AppTheme.Dark
                            ? Color.FromArgb("#DCE6F5") : Color.FromArgb("#334155")
                    });

                var choose = new Button
                {
                    Text = isCurrent ? "Active Plan" : plan.PlanCode.Equals("FREE", StringComparison.OrdinalIgnoreCase)
                        ? "Included with signup" : $"Choose {planName}",
                    CommandParameter = plan.PlanCode,
                    IsEnabled = !isCurrent && !plan.PlanCode.Equals("FREE", StringComparison.OrdinalIgnoreCase),
                    BackgroundColor = isCurrent
                        ? Color.FromArgb("#E2E8F0") : Color.FromArgb("#2563EB"),
                    TextColor = isCurrent ? Color.FromArgb("#475569") : Colors.White,
                    FontAttributes = FontAttributes.Bold,
                    CornerRadius = 10,
                    HeightRequest = 42
                };
                choose.Clicked += (sender, e) => SubscriptionPlanClicked(sender, e);
                content.Children.Add(choose);

                var card = new Border
                {
                    Content = content,
                    Padding = 14,
                    Stroke = isCurrent
                        ? Color.FromArgb("#2563EB")
                        : Application.Current?.RequestedTheme == AppTheme.Dark
                            ? Color.FromArgb("#34445F") : Color.FromArgb("#DCE5F5"),
                    StrokeThickness = isCurrent ? 1.5 : 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                    BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#111C35") : Colors.White,
                    VerticalOptions = LayoutOptions.Fill
                };
                SubscriptionPlansGrid.Children.Add(card);
                Grid.SetRow(card, index / columns);
                Grid.SetColumn(card, index % columns);
            }
        }
        catch (Exception ex)
        {
            SubscriptionPlansGrid.Children.Clear();
            SubscriptionPlansGrid.Children.Add(new Label
            {
                Text = $"Unable to load plans: {ex.Message}",
                FontSize = 12,
                TextColor = Color.FromArgb("#B45309")
            });
        }
    }

    private static List<string> ParseSubscriptionFeatures(string? featuresJson)
    {
        if (string.IsNullOrWhiteSpace(featuresJson))
            return new List<string>();

        try
        {
            return JsonSerializer.Deserialize<List<string>>(featuresJson)?
                .Where(feature => !string.IsNullOrWhiteSpace(feature)).ToList() ?? new List<string>();
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }

    private sealed class SubscriptionPlanDto
    {
        public string PlanCode { get; set; } = string.Empty;
        public string PlanName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int TrialDays { get; set; }
        public decimal MonthlyPrice { get; set; }
        public decimal QuarterlyPrice { get; set; }
        public decimal YearlyPrice { get; set; }
        public string? FeaturesJson { get; set; }
    }

    private sealed class SubscriptionCurrentDto
    {
        public int SubscriptionId { get; set; }
        public int RestaurantId { get; set; }
        public string PlanCode { get; set; } = string.Empty;
        public string? PlanName { get; set; }
        public string? PlanDescription { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime StartsDate { get; set; }
        public DateTime EndDate { get; set; }
        public string BillingCycle { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    private sealed class SubscriptionHistoryDto
    {
        public int SubscriptionId { get; set; }
        public int RestaurantId { get; set; }
        public string PlanCode { get; set; } = string.Empty;
        public string? PlanName { get; set; }
        public string BillingCycle { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime StartsDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
    }

    private void HelpMenuClicked(object? sender, EventArgs e)
    {
        ((DashboardViewModel)BindingContext).NavigateCommand.Execute("Help Support");
        ((Border)FindByName("UserMenu")).IsVisible = false;
        _ = LoadSupportTicketsAsync();
    }
    private async void LogoutMenuClicked(object? sender, EventArgs e)
    {
        try { await new AuthService().SignOutAsync(); }
        catch { RestaurantSession.Clear(); }
        ((DashboardViewModel)BindingContext).LogoutCommand.Execute(null);
        ((Border)FindByName("UserMenu")).IsVisible = false;
    }

    private async void RefreshFloorTablesClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;

        vm.RefreshTableTimers();
        await LoadTableDashboardDataAsync(vm);
        if (sender is Button button)
        {
            button.Text = "✓ Updated";
            button.IsEnabled = false;
            await Task.Delay(500);
            button.Text = "↻ Refresh";
            button.IsEnabled = true;
        }
    }

    private void AddFloorClicked(object? sender, EventArgs e)
    {
        _editingFloor = null; _editingTable = null; _editingFloorMode = true;
        ManagementPopupTitle.Text = "Add Floor"; FloorFields.IsVisible = true; TableFields.IsVisible = false;
        FloorNameEntry.Text = ""; ManagementSaveButton.Text = "Add Floor"; ManagementPopup.IsVisible = true;
    }

    private void EditFloorClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: FloorRecord floor }) return;
        _editingFloor = floor; _editingTable = null; _editingFloorMode = true;
        ManagementPopupTitle.Text = "Edit Floor"; FloorFields.IsVisible = true; TableFields.IsVisible = false;
        FloorNameEntry.Text = floor.Name; ManagementSaveButton.Text = "Save Changes"; ManagementPopup.IsVisible = true;
    }

    private async void DeleteFloorClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: FloorRecord floor }) return;
        if (!await DisplayAlertAsync("Delete floor", $"Delete {floor.Name}?", "Delete", "Cancel")) return;

        var vm = (DashboardViewModel)BindingContext;
        if (vm.Floors.Count <= 1 || vm.Tables.Any(t => t.FloorName == floor.Name))
        {
            await DisplayAlertAsync("Cannot delete floor", "Keep at least one floor. Move or delete its tables first.", "OK");
            return;
        }

        try
        {
            var service = new FloorManagementService();
            await service.DeleteFloorAsync(floor.Id);
            await LoadTableDashboardDataAsync(vm);
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to delete floor", ex.Message, "OK"); }
    }

    private void AddTableClicked(object? sender, EventArgs e)
    {
        var vm = (DashboardViewModel)BindingContext;
        if (vm.Floors.Count == 0)
        {
            _ = DisplayAlertAsync("Add a floor first", "Create a floor before adding a table.", "OK");
            return;
        }

        _editingTable = null; _editingFloor = null; _editingFloorMode = false;
        ManagementPopupTitle.Text = "Add Table"; FloorFields.IsVisible = false; TableFields.IsVisible = true;
        TableNameEntry.Text = ""; TableSeatsEntry.Text = "4";
        TableFloorPicker.ItemsSource = vm.Floors.Select(f => f.Name).ToList();
        TableFloorPicker.SelectedIndex = 0; ManagementSaveButton.Text = "Add Table"; ManagementPopup.IsVisible = true;
    }

    private void EditTableClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: TableRecord table }) return;
        var vm = (DashboardViewModel)BindingContext;
        _editingTable = table; _editingFloor = null; _editingFloorMode = false;
        ManagementPopupTitle.Text = "Edit Table"; FloorFields.IsVisible = false; TableFields.IsVisible = true;
        TableNameEntry.Text = table.Name; TableSeatsEntry.Text = table.Seats.ToString();
        TableFloorPicker.ItemsSource = vm.Floors.Select(f => f.Name).ToList();
        TableFloorPicker.SelectedItem = table.FloorName; ManagementSaveButton.Text = "Save Changes"; ManagementPopup.IsVisible = true;
    }

    private async void DeleteTableClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: TableRecord table }) return;
        if (!await DisplayAlertAsync("Delete table", $"Delete {table.Name}?", "Delete", "Cancel")) return;

        try
        {
            var service = new FloorManagementService();
            await service.DeleteTableAsync(table.Id);
            if (BindingContext is DashboardViewModel vm) await LoadTableDashboardDataAsync(vm);
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to delete table", ex.Message, "OK"); }
    }

    private void CancelManagementPopup(object? sender, EventArgs e) => ManagementPopup.IsVisible = false;

    private async void SaveManagementPopup(object? sender, EventArgs e)
    {
        var vm = (DashboardViewModel)BindingContext;

        if (_editingFloorMode)
        {
            var name = FloorNameEntry.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                await DisplayAlertAsync("Required", "Enter a floor name.", "OK");
                return;
            }

            if (vm.Floors.Any(f => !ReferenceEquals(f, _editingFloor) &&
                f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                await DisplayAlertAsync("Floor not saved", "A floor with this name already exists.", "OK");
                return;
            }

            try
            {
                var service = new OrdersPosApiService();
                if (_editingFloor is null)
                    await service.SendMenuRequestAsync<object>(HttpMethod.Post, "api/v1/floors", new { Name = name });
                else
                    await service.SendMenuRequestAsync<object>(HttpMethod.Put, $"api/v1/floors/{_editingFloor.Id}", new { Name = name });
                await LoadTableDashboardDataAsync(vm);
            }
            catch (Exception ex) { await DisplayAlertAsync("Floor not saved", ex.Message, "OK"); return; }
        }
        else
        {
            var name = TableNameEntry.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name) || !int.TryParse(TableSeatsEntry.Text, out var seats) ||
                seats < 1 || seats > 100 || TableFloorPicker.SelectedItem is not string floorName)
            {
                await DisplayAlertAsync("Check details", "Enter a table name, seats between 1 and 100, and select a floor.", "OK");
                return;
            }

            var floor = vm.Floors.FirstOrDefault(f => f.Name.Equals(floorName, StringComparison.OrdinalIgnoreCase));
            if (floor is null)
            {
                await DisplayAlertAsync("Floor required", "Select an active floor from the list.", "OK");
                return;
            }

            if (vm.Tables.Any(t => !ReferenceEquals(t, _editingTable) &&
                t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                await DisplayAlertAsync("Table not saved", "A table with this name already exists.", "OK");
                return;
            }

            try
            {
                var service = new OrdersPosApiService();
                var payload = new { Name = name, Seats = seats, FloorId = floor.Id };
                if (_editingTable is null)
                    await service.SendMenuRequestAsync<object>(HttpMethod.Post, "api/v1/tables", payload);
                else
                    await service.SendMenuRequestAsync<object>(HttpMethod.Put, $"api/v1/tables/{_editingTable.Id}", payload);
                await LoadTableDashboardDataAsync(vm);
            }
            catch (Exception ex) { await DisplayAlertAsync("Table not saved", ex.Message, "OK"); return; }
        }

        ManagementPopup.IsVisible = false;
    }

    // Reservation list, popup saves and status transitions are persisted through the restaurant-scoped API.
    private async Task LoadReservationsAsync(DashboardViewModel vm, bool showErrors = true)
    {
        vm.ReplaceReservations([]);
        try
        {
            var service = new OrdersPosApiService();
            var selectedStatus = ReservationStatusFilterPicker.SelectedItem?.ToString();
            DateTime? selectedDate = ReservationFilterDatePicker.Date;
            var result = await service.GetReservationsAsync(selectedDate, selectedStatus);
            var rows = result?.Items ?? [];
            var records = rows.Select(item => new ReservationRecord(
                $"RES-{item.ReservationId}",
                item.GuestName,
                item.MobileNumber,
                item.ReservationDate,
                item.ReservationTime,
                item.TableName ?? (item.TableId.HasValue ? $"Table {item.TableId.Value}" : "Unassigned"),
                item.GuestCount,
                item.Status,
                item.ReservationId,
                item.TableId,
                item.Notes)).ToList();
            vm.ReplaceReservations(records);
        }
        catch (Exception ex)
        {
            if (showErrors) await DisplayAlertAsync("Unable to load reservations", ex.Message, "OK");
        }
    }

    private async void RefreshReservationsClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm)
            await LoadReservationsAsync(vm);
    }

    private async void ReservationFilterChanged(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm)
            await LoadReservationsAsync(vm, showErrors: false);
    }

    private async Task EnsureReservationTablesAsync()
    {
        if (_tables.Count > 0) return;
        var service = new OrdersPosApiService();
        var tables = await service.GetTablesAsync();
        _tables.Clear();
        if (tables is not null) _tables.AddRange(tables);
    }

    private async void OpenReservationPopup(object? sender, EventArgs e)
        => await OpenReservationPopupAsync();

    private async Task OpenReservationPopupAsync()
    {
        try
        {
            await EnsureReservationTablesAsync();
            ReservationTablePicker.ItemsSource = _tables;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to load tables", ex.Message, "OK");
            return;
        }

        _editingReservation = null;
        ReservationPopupTitle.Text = "Add Reservation";
        ReservationSaveButton.Text = "Save Booking";
        ReservationGuestEntry.Text = "";
        ReservationPhoneEntry.Text = "";
        ReservationTablePicker.SelectedItem = null;
        ReservationGuestsEntry.Text = "";
        ReservationNotesEntry.Text = "";
        ReservationDatePicker.Date = DateTime.Today;
        ReservationTimePicker.Time = new TimeSpan(19, 0, 0);
        ReservationPopup.IsVisible = true;
    }

    private async void EditReservationClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.BindingContext is not ReservationRecord reservation) return;
        try
        {
            await EnsureReservationTablesAsync();
            ReservationTablePicker.ItemsSource = _tables;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to load tables", ex.Message, "OK");
            return;
        }

        _editingReservation = reservation;
        ReservationPopupTitle.Text = "Edit Reservation";
        ReservationSaveButton.Text = "Update Booking";
        ReservationGuestEntry.Text = reservation.GuestName;
        ReservationPhoneEntry.Text = reservation.Phone;
        ReservationTablePicker.SelectedItem = _tables.FirstOrDefault(t => t.TableId == reservation.TableId);
        ReservationGuestsEntry.Text = reservation.Guests.ToString();
        ReservationNotesEntry.Text = reservation.Notes;
        ReservationDatePicker.Date = reservation.ReservationDate;
        ReservationTimePicker.Time = reservation.ReservationTime;
        ReservationPopup.IsVisible = true;
    }

    private async void SaveReservationPopup(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        var guest = ReservationGuestEntry.Text?.Trim() ?? "";
        var phone = ReservationPhoneEntry.Text?.Trim() ?? "";
        var selectedTable = ReservationTablePicker.SelectedItem as TableDto;
        var reservationDate = ReservationDatePicker.Date?.Date ?? DateTime.Today;
        var reservationTime = ReservationTimePicker.Time ?? new TimeSpan(19, 0, 0);
        if (string.IsNullOrWhiteSpace(guest) || guest.Length > 150 ||
            !ValidReservationMobile(phone) ||
            !int.TryParse(ReservationGuestsEntry.Text, out var guests) || guests < 1 || guests > 100 ||
            reservationDate < DateTime.Today ||
            reservationDate > DateTime.Today.AddYears(1))
        {
            await DisplayAlertAsync("Check booking details",
                "Enter a guest name, valid mobile number, guest count and a booking date from today up to one year ahead.",
                "OK");
            return;
        }

        var request = new ReservationRequest
        {
            GuestName = guest,
            MobileNumber = phone,
            ReservationDate = reservationDate,
            ReservationTime = reservationTime,
            GuestCount = guests,
            TableId = selectedTable?.TableId,
            Notes = string.IsNullOrWhiteSpace(ReservationNotesEntry.Text) ? null : ReservationNotesEntry.Text.Trim()
        };

        ReservationSaveButton.IsEnabled = false;
        try
        {
            var service = new OrdersPosApiService();
            if (_editingReservation is null)
            {
                await service.CreateReservationAsync(request);
            }
            else
            {
                await service.UpdateReservationAsync(_editingReservation.ApiId, request);
            }

            ReservationPopup.IsVisible = false;
            _editingReservation = null;
            await LoadReservationsAsync(vm);
            await DisplayAlertAsync("Reservation saved", "Booking details have been saved to the restaurant database.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Reservation not saved", ex.Message, "OK");
        }
        finally
        {
            ReservationSaveButton.IsEnabled = true;
        }
    }

    private static bool ValidReservationMobile(string value)
    {
        var normalized = value.StartsWith("+", StringComparison.Ordinal) ? value[1..] : value;
        return normalized.Length is >= 10 and <= 15 && normalized.All(char.IsDigit);
    }

    private async Task ChangeReservationStatusAsync(ReservationRecord reservation, string status)
    {
        if (reservation.ApiId <= 0) return;
        try
        {
            var service = new OrdersPosApiService();
            await service.UpdateReservationStatusAsync(reservation.ApiId, status);
            if (BindingContext is DashboardViewModel vm)
            {
                vm.ApplyReservationStatus(reservation, status);
                await LoadReservationsAsync(vm, showErrors: false);
            }
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to update reservation", ex.Message, "OK"); }
    }

    private async void ConfirmReservationClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: ReservationRecord reservation })
            await ChangeReservationStatusAsync(reservation, "Confirmed");
    }

    private async void SeatReservationClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: ReservationRecord reservation })
            await ChangeReservationStatusAsync(reservation, "Seated");
    }

    private async void CompleteReservationClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: ReservationRecord reservation })
            await ChangeReservationStatusAsync(reservation, "Completed");
    }

    private async void CancelReservationClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: ReservationRecord reservation })
            await ChangeReservationStatusAsync(reservation, "Cancelled");
    }

    private async void NoShowReservationClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: ReservationRecord reservation })
            await ChangeReservationStatusAsync(reservation, "NoShow");
    }

    private async void DeleteReservationClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: ReservationRecord reservation } ||
            reservation.ApiId <= 0) return;
        var confirm = await DisplayAlertAsync("Delete reservation",
            $"Delete the reservation for {reservation.GuestName}?", "Delete", "Keep");
        if (!confirm) return;
        try
        {
            var service = new OrdersPosApiService();
            await service.DeleteReservationAsync(reservation.ApiId);
            if (BindingContext is DashboardViewModel vm)
                await LoadReservationsAsync(vm, showErrors: false);
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to delete reservation", ex.Message, "OK"); }
    }

    private void CancelReservationPopup(object? sender, EventArgs e)
    {
        ReservationPopup.IsVisible = false;
        _editingReservation = null;
    }


    private async Task LoadProductsAsync(DashboardViewModel vm)
    {
        _productIds.Clear();
        _menuCategoryIds.Clear();
        vm.SelfServiceProducts.Clear();
        vm.SetMenuLoadStatus("Loading categories and dishes from the API...");
        try
        {
            var service = new OrdersPosApiService();
            var categoryRows = await service.SendMenuRequestAsync<List<CategoryDto>>(HttpMethod.Get, "api/v1/categories") ?? [];
            foreach (var category in categoryRows.Where(x => x.IsActive))
                _menuCategoryIds[category.Name] = category.CategoryId;
            vm.SetMenuCategories(categoryRows.Where(x => x.IsActive).Select(x => x.Name));

            var page = await service.GetProductsAsync();
            var products = page?.Items ?? [];
            var menuItems = new List<MenuProduct>();
            vm.PosProducts.Clear();
            vm.FilteredPosProducts.Clear();
            foreach (var product in products)
            {
                var category = string.IsNullOrWhiteSpace(product.CategoryName)
                    ? (string.IsNullOrWhiteSpace(product.Category) ? "Uncategorised" : product.Category)
                    : product.CategoryName;
                var isVeg = ReadFoodType(product);
                menuItems.Add(new MenuProduct(product.Name, category, product.Price, product.Description ?? "",
                    product.IsAvailable, isVeg, product.ProductId, product.ImageUrl, product.Unit));
                if (product.IsAvailable)
                {
                    var posProduct = new MenuProduct(product.Name, category, product.Price, product.Description ?? "", isVeg: isVeg, productId: product.ProductId, imageUrl: product.ImageUrl);
                    vm.PosProducts.Add(posProduct);
                    vm.FilteredPosProducts.Add(posProduct);
                    _productIds[product.Name] = product.ProductId;
                    vm.SelfServiceProducts.Add(new MenuProduct(product.Name, category, product.Price,
                        product.Description ?? "", isVeg: isVeg, productId: product.ProductId, imageUrl: product.ImageUrl));
                }
            }
            vm.SetMenuProducts(menuItems);
            vm.TableOrderSearchText = "";
            vm.FilterSelfServiceProducts();
            vm.SetMenuLoadStatus(products.Count == 0
                ? "No dishes found. Use Add New Dish to create the first menu item."
                : $"Showing {products.Count} dish(es) from your restaurant.");
            if (FindByName("SelectedMenuCategoryTitle") is Label categoryTitle)
                categoryTitle.Text = vm.SelectedMenuCategory == "All categories" ? "All Dishes" : vm.SelectedMenuCategory;
        }
        catch (Exception ex) { vm.SetMenuLoadStatus($"Unable to load menu data: {ex.Message}"); }
    }

    private static bool ReadFoodType(object product)
    {
        var property = product.GetType().GetProperty("IsVeg");
        return property?.GetValue(product) is bool isVeg && isVeg;
    }

    private async void AddMenuCategoryClicked(object? sender, EventArgs e)
    {
        var name = await DisplayPromptAsync("Add New Category", "Enter category name", "Submit", "Cancel", "e.g. Desserts", 120);
        if (string.IsNullOrWhiteSpace(name)) return;
        try
        {
            var service = new OrdersPosApiService();
            await service.SendMenuRequestAsync<object>(HttpMethod.Post, "api/v1/categories", new { Name = name.Trim(), SortOrder = 0, IsActive = true });
            if (BindingContext is DashboardViewModel vm) await LoadProductsAsync(vm);
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to add category", ex.Message, "OK"); }
    }

    private async void EditMenuCategoryClicked(object? sender, EventArgs e)
    {
        var name = (sender as Button)?.CommandParameter?.ToString();
        if (string.IsNullOrWhiteSpace(name) || !_menuCategoryIds.TryGetValue(name, out var id)) return;
        var updated = await DisplayPromptAsync("Edit Category", "Update category name", "Submit", "Cancel", "Category name", 120, initialValue: name);
        if (string.IsNullOrWhiteSpace(updated)) return;
        try
        {
            var service = new OrdersPosApiService();
            await service.SendMenuRequestAsync<object>(HttpMethod.Put, $"api/v1/categories/{id}", new { Name = updated.Trim(), SortOrder = 0, IsActive = true });
            if (BindingContext is DashboardViewModel vm) await LoadProductsAsync(vm);
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to update category", ex.Message, "OK"); }
    }

    private async void DeleteMenuCategoryClicked(object? sender, EventArgs e)
    {
        var name = (sender as Button)?.CommandParameter?.ToString();
        if (string.IsNullOrWhiteSpace(name) || !_menuCategoryIds.TryGetValue(name, out var id)) return;
        var submit = await DisplayAlertAsync("Confirm Delete", $"Are you sure you want to delete the category '{name}'?", "Submit", "Cancel");
        if (!submit) return;
        try
        {
            var service = new OrdersPosApiService();
            await service.SendMenuRequestAsync<object>(HttpMethod.Delete, $"api/v1/categories/{id}");
            if (BindingContext is DashboardViewModel vm) await LoadProductsAsync(vm);
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to delete category", ex.Message, "OK"); }
    }

    private void MenuCategorySelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        var selected = e.CurrentSelection.FirstOrDefault()?.ToString() ?? "All categories";
        vm.SelectedMenuCategory = selected;
        if (FindByName("SelectedMenuCategoryTitle") is Label title)
            title.Text = selected == "All categories" ? "All Dishes" : selected;
    }

    private void MenuAvailabilityFilterChanged(object? sender, EventArgs e)
    {
        if (sender is Picker picker && BindingContext is DashboardViewModel vm && picker.SelectedItem is string filter)
            vm.MenuAvailabilityFilter = filter;
    }

    private void AddMenuItemClicked(object? sender, EventArgs e)
    {
        _editingMenuProductId = null;
        MenuItemPopupTitle.Text = "Add Item";
        MenuItemNameEntry.Text = "";
        MenuItemQuantityEntry.Text = "1";
        MenuItemUnitPicker.SelectedItem = "Piece";
        MenuItemPriceEntry.Text = "";
        MenuItemDescriptionEntry.Text = "";
        MenuItemImageUrlEntry.Text = "";
        ClearMenuItemImages();
        MenuItemFoodTypePicker.SelectedIndex = 0;
        MenuItemCategoryPicker.ItemsSource = _menuCategoryIds.Keys.OrderBy(x => x).ToList();
        MenuItemCategoryPicker.SelectedItem = MenuItemCategoryPicker.ItemsSource.Cast<string>().FirstOrDefault();
        SetMenuItemStatus(true);
        MenuItemPopup.IsVisible = true;
    }

    private void EditMenuItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not MenuProduct product) return;
        _editingMenuProductId = product.ProductId;
        MenuItemPopupTitle.Text = "Edit Item";
        MenuItemNameEntry.Text = product.Name;
        MenuItemCategoryPicker.ItemsSource = _menuCategoryIds.Keys.OrderBy(x => x).ToList();
        MenuItemCategoryPicker.SelectedItem = product.Category;
        MenuItemPriceEntry.Text = product.Price.ToString(CultureInfo.InvariantCulture);
        MenuItemDescriptionEntry.Text = product.Description;
        MenuItemImageUrlEntry.Text = product.ImageUrl;
        ClearMenuItemImages();
        MenuItemFoodTypePicker.SelectedIndex = product.IsVeg ? 0 : 1;
        SetMenuItemUnit(product.Unit);
        SetMenuItemStatus(product.IsAvailable);
        MenuItemPopup.IsVisible = true;
    }

    private void SetMenuItemUnit(string? unit)
    {
        var parts = (unit ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        MenuItemQuantityEntry.Text = parts.Length > 0 ? parts[0] : "1";
        var knownUnits = new[] { "Cup", "ML", "KG", "Gram", "Litre", "Piece", "Plate", "Glass" };
        MenuItemUnitPicker.SelectedItem = parts.Length > 1
            ? knownUnits.FirstOrDefault(x => x.Equals(parts[1], StringComparison.OrdinalIgnoreCase)) ?? "Piece"
            : "Piece";
    }

    private void SetMenuItemStatus(bool active)
    {
        _menuItemIsActive = active;
        MenuItemActiveButton.BackgroundColor = active ? Color.FromArgb("#087F8C") : Color.FromArgb("#EDF3F5");
        MenuItemActiveButton.TextColor = active ? Colors.White : Color.FromArgb("#475569");
        MenuItemInactiveButton.BackgroundColor = active ? Color.FromArgb("#EDF3F5") : Color.FromArgb("#DC2626");
        MenuItemInactiveButton.TextColor = active ? Color.FromArgb("#475569") : Colors.White;
        MenuItemActiveButton.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;
        MenuItemInactiveButton.FontAttributes = active ? FontAttributes.None : FontAttributes.Bold;
    }

    private void MenuItemActiveClicked(object? sender, EventArgs e) => SetMenuItemStatus(true);
    private void MenuItemInactiveClicked(object? sender, EventArgs e) => SetMenuItemStatus(false);

    private async void AddMenuCategoryFromPopupClicked(object? sender, EventArgs e)
    {
        var name = await DisplayPromptAsync("Add Category", "Enter the new category name", "Add", "Cancel", "e.g. Beverages", 80);
        if (string.IsNullOrWhiteSpace(name)) return;
        var normalized = name.Trim();
        if (_menuCategoryIds.ContainsKey(normalized))
        {
            await DisplayAlertAsync("Category exists", "This category is already available.", "OK");
            MenuItemCategoryPicker.SelectedItem = normalized;
            return;
        }
        try
        {
            var service = new OrdersPosApiService();
            await service.SendMenuRequestAsync<object>(HttpMethod.Post, "api/v1/categories",
                new { Name = normalized, SortOrder = 0, IsActive = true });
            if (BindingContext is DashboardViewModel vm)
            {
                await LoadProductsAsync(vm);
                MenuItemCategoryPicker.ItemsSource = _menuCategoryIds.Keys.OrderBy(x => x).ToList();
                MenuItemCategoryPicker.SelectedItem = normalized;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to add category", ex.Message, "OK");
        }
    }

    private void ClearMenuItemImages()
    {
        _menuItemImageBytes.Clear();
        _selectedMenuImagePath = null;
        if (FindByName("MenuItemImagePreview") is Image preview)
        {
            preview.Source = null;
            preview.IsVisible = false;
        }
        if (FindByName("MenuItemImageFileName") is Label fileName)
            fileName.Text = "No image selected";
    }

    private void ClearMenuItemImagesClicked(object? sender, EventArgs e) => ClearMenuItemImages();

    private async void ChooseMenuItemImagesClicked(object? sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select menu item image",
                FileTypes = FilePickerFileType.Images
            });
            if (result is null) return;

            _selectedMenuImagePath = result.FullPath;
            if (FindByName("MenuItemImagePreview") is Image preview)
            {
                preview.Source = ImageSource.FromFile(result.FullPath);
                preview.IsVisible = true;
            }
            if (FindByName("MenuItemImageFileName") is Label fileName)
                fileName.Text = result.FileName;

            await DisplayAlertAsync("Image selected", "The image is selected for preview. The current API only stores hosted HTTP/HTTPS image URLs; it does not yet upload local files to server storage.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to select image", ex.Message, "OK");
        }
    }

    private void CancelMenuItemPopup(object? sender, EventArgs e)
    {
        MenuItemPopup.IsVisible = false;
        ClearMenuItemImages();
    }

    private async void SaveMenuItemPopup(object? sender, EventArgs e)
    {
        var name = MenuItemNameEntry.Text?.Trim();
        var category = MenuItemCategoryPicker.SelectedItem?.ToString();
        var description = MenuItemDescriptionEntry.Text?.Trim();
        var imageUrl = MenuItemImageUrlEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(category) ||
            !decimal.TryParse(MenuItemQuantityEntry.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var quantity) || quantity <= 0 ||
            MenuItemUnitPicker.SelectedItem is not string unitName ||
            !decimal.TryParse(MenuItemPriceEntry.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var price) || price <= 0)
        {
            await DisplayAlertAsync("Required fields", "Enter item name, category, valid quantity, unit and price.", "OK");
            return;
        }
        if (!_menuCategoryIds.ContainsKey(category))
        {
            await DisplayAlertAsync("Select category", "Choose an existing category or use Add Category in this popup.", "OK");
            return;
        }

        var available = _menuItemIsActive;
        var isVeg = MenuItemFoodTypePicker.SelectedIndex != 1;
        var unit = $"{quantity.ToString("0.##", CultureInfo.InvariantCulture)} {unitName}";
        try
        {
            var service = new OrdersPosApiService();
            var payload = new
            {
                Name = name,
                Category = category,
                Description = description,
                Price = price,
                Unit = unit,
                ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl,
                IsVeg = isVeg
            };
            if (_editingMenuProductId.HasValue)
            {
                await service.SendMenuRequestAsync<object>(HttpMethod.Put, $"api/v1/products/{_editingMenuProductId.Value}", payload);
                await service.SendMenuRequestAsync<object>(HttpMethod.Put, $"api/v1/products/{_editingMenuProductId.Value}/availability", new { IsAvailable = available });
            }
            else
            {
                await service.SendMenuRequestAsync<object>(HttpMethod.Post, "api/v1/products", payload);
                if (!available)
                {
                    var refreshed = await service.GetProductsAsync();
                    var created = refreshed?.Items?.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                    if (created != null)
                        await service.SendMenuRequestAsync<object>(HttpMethod.Put, $"api/v1/products/{created.ProductId}/availability", new { IsAvailable = false });
                }
            }
            MenuItemPopup.IsVisible = false;
            if (BindingContext is DashboardViewModel vm) await LoadProductsAsync(vm);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to save item", ex.Message, "OK");
        }
    }

    private async void DeleteMenuItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not MenuProduct product || product.ProductId == 0) return;
        var submit = await DisplayAlertAsync("Confirm Delete", $"Are you sure you want to delete '{product.Name}'?", "Submit", "Cancel");
        if (!submit) return;
        try
        {
            var service = new OrdersPosApiService();
            await service.SendMenuRequestAsync<object>(HttpMethod.Delete, $"api/v1/products/{product.ProductId}");
            if (BindingContext is DashboardViewModel vm) await LoadProductsAsync(vm);
        }
        catch (Exception ex) { await DisplayAlertAsync("Unable to delete dish", ex.Message, "OK"); }
    }

    private async void RefreshMenuClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm) await LoadProductsAsync(vm);
    }

    private void MenuSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (BindingContext is DashboardViewModel vm) vm.MenuSearchText = e.NewTextValue ?? "";
    }

    private void MenuCategoryChanged(object? sender, EventArgs e)
    {
        if (sender is Picker picker && BindingContext is DashboardViewModel vm && picker.SelectedItem is string category)
            vm.SelectedMenuCategory = category;
    }

    private async Task LoadTableDashboardDataAsync(DashboardViewModel vm, bool showErrors = true)
    {
        try
        {
            var service = new FloorManagementService();

            // The feature service fetches both API resources before the UI collections
            // are synchronized, so a failed request never clears visible data.
            var snapshot = await service.GetSnapshotAsync();
            var activeFloors = snapshot.Floors
                .Where(f => f.IsActive && f.FloorId > 0 && !string.IsNullOrWhiteSpace(f.Name))
                .GroupBy(f => f.FloorId)
                .Select(g => g.First())
                .ToList();

            var floorNames = activeFloors.ToDictionary(f => f.FloorId, f => f.Name.Trim());
            var tableRecords = snapshot.Tables
                .Where(t => t.TableId > 0 && !string.IsNullOrWhiteSpace(t.Name))
                .GroupBy(t => t.TableId)
                .Select(g => g.First())
                .Select(table =>
                {
                    var status = string.IsNullOrWhiteSpace(table.Status) ? "Available" : table.Status.Trim();
                    var floorName = floorNames.TryGetValue(table.FloorId, out var name)
                        ? name
                        : (!string.IsNullOrWhiteSpace(table.FloorName) ? table.FloorName.Trim() : "Unassigned floor");
                    var detail = status switch
                    {
                        "Available" => "Ready for guests",
                        "Order Placed" => "KOT sent • Waiting for kitchen",
                        "Preparing" => "Kitchen preparing",
                        "Ready" => "Order ready to serve",
                        "Served" => "Order served • Awaiting cashier",
                        _ => status
                    };
                    return new TableRecord(table.TableId, table.Name.Trim(), table.Seats, status,
                        0, "₹0.00", detail, floorName);
                })
                .ToList();

            // Synchronize by stable API IDs and retain existing observable items.
            var activeFloorIds = activeFloors.Select(f => f.FloorId).ToHashSet();
            for (var index = vm.Floors.Count - 1; index >= 0; index--)
                if (!activeFloorIds.Contains(vm.Floors[index].Id))
                    vm.Floors.RemoveAt(index);

            foreach (var floor in activeFloors)
            {
                var existingFloor = vm.Floors.FirstOrDefault(x => x.Id == floor.FloorId);
                if (existingFloor is null)
                    vm.Floors.Add(new FloorRecord(floor.FloorId, floor.Name.Trim()));
                else
                    existingFloor.Name = floor.Name.Trim();
            }

            var activeTableIds = tableRecords.Select(t => t.Id).ToHashSet();
            for (var index = vm.Tables.Count - 1; index >= 0; index--)
                if (!activeTableIds.Contains(vm.Tables[index].Id))
                    vm.Tables.RemoveAt(index);

            foreach (var table in tableRecords)
            {
                var existingTable = vm.Tables.FirstOrDefault(x => x.Id == table.Id);
                if (existingTable is null)
                    vm.Tables.Add(table);
                else
                    existingTable.ApplyApiSnapshot(table.Name, table.Seats, table.Status,
                        table.DetailText, table.FloorName);
            }

            UiLog.Information("FloorManagement",
                "Floor/table data refreshed. Floors: {FloorCount}, Tables: {TableCount}",
                activeFloors.Count, tableRecords.Count);
        }
        catch (Exception ex)
        {
            UiLog.Error("FloorManagement", ex, "Failed to load floor and table management data");
            if (showErrors)
                await DisplayAlertAsync("Floor & Tables unavailable",
                    $"Could not refresh floor/table data. Existing data has been kept. {ex.Message}", "OK");
        }
    }

    private async void RefreshBillsClicked(object? sender, EventArgs e)
    {
        if (BindingContext is DashboardViewModel vm) await LoadBillsAsync(vm);
    }

    private async void MarkBillPaidClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: BillRecord bill } || BindingContext is not DashboardViewModel vm)
            return;
        if (!bill.CanMarkPaid || bill.ApiId <= 0) return;
        if (!await DisplayAlertAsync("Confirm payment", $"Record payment as Cash and mark invoice {bill.InvoiceNumber} as Paid?", "Confirm", "Cancel"))
            return;

        try
        {
            await new OrdersPosApiService().MarkBillPaidAsync(bill.ApiId);
            await LoadBillsAsync(vm);
            await LoadOrdersAsync(vm);
            await LoadTableDashboardDataAsync(vm, showErrors: false);
            await DisplayAlertAsync("Payment status updated", $"{bill.InvoiceNumber} is now marked Paid in the restaurant database.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to update bill", ex.Message, "OK");
        }
    }


    private async Task LoadBillsAsync(DashboardViewModel vm)
    {
        vm.Bills.Clear();
        try
        {
            var page = await new OrdersPosApiService().GetBillsAsync();
            foreach (var bill in page?.Items ?? [])
            {
                vm.Bills.Add(new BillRecord(
                    bill.InvoiceNumber,
                    bill.CustomerName,
                    bill.OrderType,
                    bill.Total,
                    bill.Status,
                    bill.CreatedAt,
                    bill.PaymentMethod,
                    bill.Subtotal,
                    bill.Discount,
                    bill.Tax,
                    bill.CashReceived,
                    bill.ChangeAmount,
                    bill.ItemSummary,
                    bill.BillId));
            }
        }
        catch (Exception ex)
        {
            vm.Bills.Clear();
            await DisplayAlertAsync("Bills API unavailable", ex.Message, "OK");
        }
    }

    private async Task LoadOrdersAsync(DashboardViewModel vm)
    {
        _orderIds.Clear();
        vm.Orders.Clear();
        try
        {
            var service = new OrdersPosApiService();
            var page = await service.GetOrdersAsync();
            var tableRows = await service.GetTablesAsync();
            _tables.Clear();
            if (tableRows is not null) _tables.AddRange(tableRows);
            foreach (var row in page?.Items ?? [])
            {
                _orderIds[row.OrderNumber] = row.OrderId;
                var tableName = row.TableId.HasValue
                    ? _tables.FirstOrDefault(t => t.TableId == row.TableId.Value)?.Name ?? row.OrderType
                    : row.OrderType;
                vm.Orders.Add(new OrderRecord(row.OrderNumber,
                    string.IsNullOrWhiteSpace(row.ItemSummary) ? (row.CustomerName ?? row.OrderType) : row.ItemSummary,
                    tableName, Math.Max(1, row.Quantity), row.Status, row.CreatedAt));
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Orders API unavailable", ex.Message, "OK");
        }
    }

    private void PosTotalsChanged(object? sender, TextChangedEventArgs e) => UpdatePosTotals();

    private void PosPaymentMethodChanged(object? sender, EventArgs e)
    {
        if (FindByName("PosCashReceivedEntry") is Entry)
            UpdatePosTotals();
    }

    private void UpdatePosTotals()
    {
        if (BindingContext is not DashboardViewModel vm ||
            FindByName("PosDiscountEntry") is not Entry discountEntry ||
            FindByName("PosTaxEntry") is not Entry taxEntry ||
            FindByName("PosCashReceivedEntry") is not Entry cashEntry ||
            FindByName("PosPaymentPicker") is not Picker paymentPicker ||
            FindByName("PosDiscountAmountLabel") is not Label discountLabel ||
            FindByName("PosTaxAmountLabel") is not Label taxLabel ||
            FindByName("PosGrandTotalLabel") is not Label totalLabel ||
            FindByName("PosChangeBalanceLabel") is not Label balanceLabel)
            return;
        decimal.TryParse(discountEntry.Text, out var discount);
        decimal.TryParse(taxEntry.Text, out var tax);
        decimal.TryParse(cashEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var tendered);
        vm.PosDiscountPercent = Math.Clamp(discount, 0m, 100m);
        vm.PosTaxPercent = Math.Clamp(tax, 0m, 100m);
        discountLabel.Text = vm.PosDiscountAmountText;
        taxLabel.Text = vm.PosTaxAmountText;
        totalLabel.Text = vm.PosGrandTotalText;
        var method = paymentPicker.SelectedItem?.ToString() ?? "Cash";
        var paid = method.Equals("Unpaid", StringComparison.OrdinalIgnoreCase) ? 0m :
            method.Equals("Cash", StringComparison.OrdinalIgnoreCase) ? Math.Min(vm.PosGrandTotal, Math.Max(0m, tendered)) :
            tendered > 0 ? Math.Min(vm.PosGrandTotal, tendered) : vm.PosGrandTotal;
        var balance = Math.Max(0m, vm.PosGrandTotal - paid);
        var change = method.Equals("Cash", StringComparison.OrdinalIgnoreCase) ? Math.Max(0m, tendered - paid) : 0m;
        balanceLabel.Text = change > 0
            ? $"Change: ₹{change:N2}"
            : balance > 0 ? $"Balance due: ₹{balance:N2}" : "No balance due";
    }
    private async void RefreshPosMenuClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        await LoadProductsAsync(vm);
    }

    private async void PosCheckoutClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not DashboardViewModel vm) return;
        decimal.TryParse(((Entry)FindByName("PosCashReceivedEntry")).Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var tendered);
        var selectedMethod = ((Picker)FindByName("PosPaymentPicker")).SelectedItem?.ToString() ?? "Cash";
        var method = selectedMethod.Equals("Other", StringComparison.OrdinalIgnoreCase) ? "Online" : selectedMethod;
        if (vm.PosCart.Count == 0)
        {
            await DisplayAlertAsync("Cannot checkout", "Add at least one product to the bill.", "OK");
            return;
        }
        var customer = ((Entry)FindByName("PosCustomerEntry")).Text?.Trim() ?? "";
        var orderTarget = ((Entry)FindByName("PosTableEntry")).Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(customer) || string.IsNullOrWhiteSpace(orderTarget))
        {
            await DisplayAlertAsync("Missing details", "Enter customer name and table / order type.", "OK");
            return;
        }

        var tableRows = _tables.Count > 0 ? _tables : await new OrdersPosApiService().GetTablesAsync() ?? [];
        if (_tables.Count == 0) _tables.AddRange(tableRows);
        var selectedTable = tableRows.FirstOrDefault(t => t.Name.Equals(orderTarget, StringComparison.OrdinalIgnoreCase));
        if (selectedTable is null)
        {
            var enteredDigits = new string(orderTarget.Where(char.IsDigit).ToArray());
            if (int.TryParse(enteredDigits, out var enteredNumber))
                selectedTable = tableRows.FirstOrDefault(t => int.TryParse(new string(t.Name.Where(char.IsDigit).ToArray()), out var tableNumber) && tableNumber == enteredNumber);
        }
        int? tableId = selectedTable?.TableId;
        var orderType = tableId.HasValue ? "DineIn" :
            orderTarget.Equals("Delivery", StringComparison.OrdinalIgnoreCase) ? "Delivery" :
            orderTarget.Equals("Takeaway", StringComparison.OrdinalIgnoreCase) || orderTarget.Equals("Take Away", StringComparison.OrdinalIgnoreCase) ? "Takeaway" : null;
        if (orderType is null)
        {
            await DisplayAlertAsync("Invalid table / order type", "Select an existing table name, Takeaway or Delivery.", "OK");
            return;
        }

        var items = vm.PosCart.Where(line => line.Quantity > 0 && line.ProductId > 0)
            .Select(line => new PosCheckoutItem(line.ProductId, line.Quantity, null)).ToList();
        if (items.Count == 0 || items.Count != vm.PosCart.Count)
        {
            await DisplayAlertAsync("Menu item unavailable", "One or more cart items are no longer available. Refresh the menu and try again.", "OK");
            return;
        }

        var discountAmount = Math.Round(vm.PosSubtotal * vm.PosDiscountPercent / 100m, 2);
        var taxAmount = Math.Round((vm.PosSubtotal - discountAmount) * vm.PosTaxPercent / 100m, 2);
        var payable = vm.PosGrandTotal;
        decimal amountPaid = 0m;
        decimal cashReceived = 0m;

        if (!method.Equals("Unpaid", StringComparison.OrdinalIgnoreCase))
        {
            if (method.Equals("Cash", StringComparison.OrdinalIgnoreCase))
            {
                if (tendered <= 0)
                {
                    await DisplayAlertAsync("Cash required", "Enter the cash received. A smaller amount will be recorded as a partial payment.", "OK");
                    return;
                }
                amountPaid = Math.Min(payable, tendered);
                cashReceived = tendered;
            }
            else
            {
                amountPaid = tendered > 0 ? Math.Min(payable, tendered) : payable;
            }
        }

        if (amountPaid > 0 &&
            !await DisplayAlertAsync("Payment confirmation",
                $"Record ₹{amountPaid:N2} by {method}?\nInvoice total: ₹{payable:N2}\nBalance: ₹{Math.Max(0m, payable - amountPaid):N2}\nNo external payment gateway will be charged.",
                "Continue", "Cancel"))
            return;

        try
        {
            var service = new OrdersPosApiService();
            var result = await service.CheckoutAsync(new PosCheckoutRequest(
                customer, orderType, tableId, discountAmount, taxAmount, method, cashReceived, items, amountPaid));
            if (result is null || result.OrderId <= 0 || result.BillId is null || string.IsNullOrWhiteSpace(result.InvoiceNumber))
                throw new InvalidOperationException("POS checkout did not return a saved order and invoice.");

            var change = method.Equals("Cash", StringComparison.OrdinalIgnoreCase)
                ? Math.Max(0m, cashReceived - amountPaid) : 0m;
            var balanceDue = Math.Max(0m, result.Total - result.AmountPaid);

            vm.PosCart.Clear();
            ((Entry)FindByName("PosCashReceivedEntry")).Text = "";
            ((Entry)FindByName("PosDiscountEntry")).Text = "0";
            ((Entry)FindByName("PosTaxEntry")).Text = "5";
            ((Label)FindByName("PosDiscountAmountLabel")).Text = vm.PosDiscountAmountText;
            ((Label)FindByName("PosTaxAmountLabel")).Text = vm.PosTaxAmountText;
            ((Label)FindByName("PosGrandTotalLabel")).Text = vm.PosGrandTotalText;
            ((Label)FindByName("PosChangeBalanceLabel")).Text = change > 0
                ? $"Change: ₹{change:N2}"
                : balanceDue > 0 ? $"Balance due: ₹{balanceDue:N2}" : "No balance due";
            await LoadOrdersAsync(vm);
            await LoadBillsAsync(vm);
            await LoadTableDashboardDataAsync(vm, showErrors: false);
            await DisplayAlertAsync("POS checkout saved",
                $"Order: {result.OrderNumber}\nKOT: {result.TicketId}\nInvoice: {result.InvoiceNumber}\nTotal: ₹{result.Total:N2}\nPaid: ₹{result.AmountPaid:N2}\nBalance: ₹{balanceDue:N2}\nChange: ₹{change:N2}\nStatus: {result.PaymentStatus}",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("POS checkout failed", ex.Message, "OK");
        }
    }

    private async void ViewInvoiceClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: BillRecord bill }) return;
        var details = $"Invoice: {bill.InvoiceNumber}\nCustomer: {bill.Customer}\nTable / Type: {bill.Table}\nItems: {bill.Items}\nSubtotal: ₹{bill.Subtotal:N2}\nDiscount: ₹{bill.Discount:N2}\nTax: ₹{bill.Tax:N2}\nTotal: {bill.AmountText}\nPayment: {bill.PaymentMethod}\nPaid: ₹{bill.CashReceived:N2}\nChange: ₹{bill.Change:N2}\nStatus: {bill.Status}\nCreated: {bill.CreatedText}";
        var action = await DisplayActionSheetAsync(bill.InvoiceNumber, "Close", null, "Share / download invoice", "View details");
        if (action == "Share / download invoice")
        {
            var path = Path.Combine(FileSystem.CacheDirectory, $"{bill.InvoiceNumber}.txt");
            await File.WriteAllTextAsync(path, details);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = bill.InvoiceNumber,
                File = new ShareFile(path)
            });
        }
        else if (action == "View details")
            await DisplayAlertAsync(bill.InvoiceNumber, details, "Close");
    }

    private void UpdateNavigationSelection(string selected)
    {
        UpdateButtons(((Grid)FindByName("Sidebar")), selected, mobile: false);
        UpdateButtons(((ScrollView)FindByName("MobileNavigation")), selected, mobile: true);
    }

    private static void UpdateButtons(Element root, string selected, bool mobile)
    {
        if (root is Border navItem)
        {
            var tap = navItem.GestureRecognizers.OfType<TapGestureRecognizer>().FirstOrDefault();
            if (tap?.CommandParameter is string navSection)
            {
                var active = navSection.Equals(selected, StringComparison.OrdinalIgnoreCase);
                navItem.BackgroundColor = Color.FromArgb(active ? "#2563EB" : "#EEF2FF");
                if (navItem.Content is Grid navGrid)
                {
                    foreach (var child in navGrid.Children)
                    {
                        if (child is Label label)
                        {
                            label.TextColor = Color.FromArgb(active ? "#FFFFFF" : "#334155");
                            if (Grid.GetColumn(label) == 1)
                                label.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;
                        }
                    }
                }
            }
        }
        if (root is Button button && button.CommandParameter is string section)
        {
            var active = section.Equals(selected, StringComparison.OrdinalIgnoreCase);
            button.BackgroundColor = Color.FromArgb(active ? "#2563EB" : "#EEF2FF");
            button.BorderColor = button.BackgroundColor;
            button.BorderWidth = 0;
            button.TextColor = Color.FromArgb(active ? "#FFFFFF" : mobile ? "#1E3A8A" : "#DCE6FF");
            button.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;
            button.CornerRadius = 9;
        }
        if (root is IElementController controller)
            foreach (var child in controller.LogicalChildren)
                if (child is Element element) UpdateButtons(element, selected, mobile);
    }
}
