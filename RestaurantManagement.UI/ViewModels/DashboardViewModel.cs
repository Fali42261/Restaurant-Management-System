using System.Collections.ObjectModel;
using System.Windows.Input;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.Services;

namespace RestaurantManagement.UI.ViewModels;

public sealed class DashboardViewModel : BaseViewModel
{
    private string _searchText = "";
    private string _menuSearchText = "";
    private string _selectedMenuCategory = "All categories";
    private string _menuAvailabilityFilter = "All dishes";
    private string _menuLoadStatus = "Loading menu items...";
    private string _selectedSection = "Dashboard";
    private string _reportPeriod = "Today";
    private string _selectedFloorFilter = "All Floors";
    private decimal _posDiscountPercent;
    private decimal _posTaxPercent = 5m;
    private decimal _posDiscountAmount;
    private decimal _posTaxAmount;
    private string _posSearchText = "";
    private string _selfServiceSearchText = "";
    private string _selectedSelfServiceCategory = "All categories";
    private string _todayRevenueText = "Loading...";
    private string _activeOrdersText = "—";
    private string _todayOrdersDetailText = "Loading live data";
    private string _occupiedTablesText = "—";
    private string _availableTablesText = "—";
    private string _todayReservationsText = "—";
    private string _upcomingGuestsText = "Loading live data";
    private string _dashboardDataStatus = "Loading live restaurant data...";

    private static readonly Dictionary<string, string> Descriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Dashboard"] = "Business performance and restaurant overview.",
        ["Orders"] = "Create, view, edit and delete restaurant orders.",
        ["Settings"] = "Manage your restaurant application preferences.",
        ["Subscription"] = "View the free trial and compare monthly, quarterly and yearly plans.",
        ["Help Support"] = "Get help with using swapDigit and contact support.",
        ["Tables"] = "Live table availability, order and dining status.",
        ["POS Billing"] = "Point of sale billing workspace.",
        ["Self Service"] = "Self-service ordering workspace.",
        ["KOT"] = "Kitchen order ticket queue.",
        ["Reservations"] = "Manage bookings, guest details and reservation status.",
        ["Sales / Bills"] = "Sales transactions and customer bills.",
        ["Store / Godown"] = "Manage stock items, stock IN/OUT and inventory movement.",
        ["Reports"] = "Review daily sales and operational reports.",
        ["Floors and Tables"] = "Manage restaurant floors and table setup.",
        ["Menu Management"] = "Manage restaurant menu items and categories.",
        ["Customers"] = "Manage restaurant customer information.",
        ["Staff Management"] = "Manage restaurant staff and access.",
        ["Inventory"] = "Manage restaurant stock and inventory."
    };

    public DashboardViewModel()
    {
        Title = "Business Dashboard";
        LogoutCommand = new Command(async () => await Shell.Current.GoToAsync("//LoginPage"));
        NavigateCommand = new Command<string>(Navigate);
        TableActionCommand = new Command<string>(async tableId => await ExecuteTableActionAsync(tableId));
        AddReservationCommand = new Command(async () => await ExecuteAddReservationAsync());
        ViewBillCommand = new Command<BillRecord>(b => { if (b != null) SelectedBill = b; });
        SupportCommand = new Command(() => Navigate("Help Support"));
        NotificationCommand = new Command(async () => await ExecuteNotificationAsync());

        Floors = new ObservableCollection<FloorRecord>();
        Tables = new ObservableCollection<TableRecord>();
        VisibleTables = new ObservableCollection<TableRecord>();
        FloorFilterOptions = new ObservableCollection<string> { "All Floors" };
        Floors.CollectionChanged += (_, _) => { RefreshFloorFilterOptions(); OnPropertyChanged(nameof(TotalFloorCount)); OnPropertyChanged(nameof(IsFloorListEmpty)); OnPropertyChanged(nameof(ShowFloorFilter)); };
        Tables.CollectionChanged += (_, _) => { RefreshVisibleTables(); NotifyTableCounts(); OnPropertyChanged(nameof(TotalManagedTableCount)); OnPropertyChanged(nameof(TotalSeatCapacity)); OnPropertyChanged(nameof(IsTableListEmpty)); };

        Orders = new ObservableCollection<OrderRecord>();
        Orders.CollectionChanged += (_, _) => { NotifyOrderCounts(); NotifyReportSummary(); };
        Reservations = new ObservableCollection<ReservationRecord>();
        Reservations.CollectionChanged += (_, _) => { NotifyReservationCounts(); NotifyReportSummary(); };
        Bills = new ObservableCollection<BillRecord>();
        Bills.CollectionChanged += (_, _) => { NotifySalesSummary(); NotifyReportSummary(); };
        SelfServiceProducts = new ObservableCollection<MenuProduct>();
        FilteredSelfServiceProducts = new ObservableCollection<MenuProduct>();
        MenuManagementProducts = new ObservableCollection<MenuProduct>();
        FilteredMenuProducts = new ObservableCollection<MenuProduct>();
        MenuCategories = new ObservableCollection<string> { "All categories" };
        SelfServiceCart = new ObservableCollection<CartLine>();
        PosProducts = new ObservableCollection<MenuProduct>();
        FilteredPosProducts = new ObservableCollection<MenuProduct>();
        PosCart = new ObservableCollection<CartLine>();
        PosCart.CollectionChanged += (_, _) => RefreshPosTotals();
        AddPosToCartCommand = new Command<MenuProduct>(AddPosToCart);
        IncreasePosQuantityCommand = new Command<CartLine>(line => { if (line != null) { line.Quantity++; RefreshPosTotals(); } });
        DecreasePosQuantityCommand = new Command<CartLine>(line => { if (line != null) { if (line.Quantity <= 1) PosCart.Remove(line); else line.Quantity--; RefreshPosTotals(); } });
        RemovePosCartLineCommand = new Command<CartLine>(line => { if (line != null) PosCart.Remove(line); });
        TableOrderCart = new ObservableCollection<CartLine>();
        TableOrderCart.CollectionChanged += (_, _) => RefreshTableOrderTotals();
        AddTableOrderItemCommand = new Command<MenuProduct>(AddTableOrderItem);
        IncreaseTableOrderQuantityCommand = new Command<CartLine>(line => ChangeTableOrderQuantity(line, 1));
        DecreaseTableOrderQuantityCommand = new Command<CartLine>(line => ChangeTableOrderQuantity(line, -1));
        RemoveTableOrderItemCommand = new Command<CartLine>(RemoveTableOrderItem);
        SelfServiceCart.CollectionChanged += (_, _) => { OnPropertyChanged(nameof(CartTotalText)); OnPropertyChanged(nameof(SelfServiceSubtotalText)); OnPropertyChanged(nameof(SelfServiceTaxText)); OnPropertyChanged(nameof(SelfServiceTotalText)); };
        KitchenTickets = new ObservableCollection<KotTicket>();
        AddToCartCommand = new Command<string>(AddToCart);
        IncreaseSelfServiceQuantityCommand = new Command<CartLine>(line => { if (line is not null) { line.Quantity++; NotifySelfServiceCartTotals(); } });
        DecreaseSelfServiceQuantityCommand = new Command<CartLine>(line => { if (line is not null) { if (line.Quantity <= 1) SelfServiceCart.Remove(line); else line.Quantity--; NotifySelfServiceCartTotals(); } });
        RemoveCartLineCommand = new Command<CartLine>(line => { if (line != null) SelfServiceCart.Remove(line); });
        AdvanceKotCommand = new Command<KotTicket>(async ticket => await AdvanceKotAsync(ticket));
        CancelKotCommand = new Command<KotTicket>(async ticket => await CancelKotAsync(ticket));
        RefreshKitchenCommand = new Command(async () => await RefreshKitchenAsync());
        LoadMoreKitchenTicketsCommand = new Command(async () => await LoadMoreKitchenTicketsAsync());
        NotifyOrderCounts();
        _ = LoadDashboardSummaryAsync();
        _ = LoadDashboardAnalyticsAsync();
    }

    public string TodayRevenueText { get => _todayRevenueText; private set => SetProperty(ref _todayRevenueText, value); }
    public string ActiveOrdersText { get => _activeOrdersText; private set => SetProperty(ref _activeOrdersText, value); }
    public string TodayOrdersDetailText { get => _todayOrdersDetailText; private set => SetProperty(ref _todayOrdersDetailText, value); }
    public string OccupiedTablesText { get => _occupiedTablesText; private set => SetProperty(ref _occupiedTablesText, value); }
    public string AvailableTablesText { get => _availableTablesText; private set => SetProperty(ref _availableTablesText, value); }
    public string TodayReservationsText { get => _todayReservationsText; private set => SetProperty(ref _todayReservationsText, value); }
    public string UpcomingGuestsText { get => _upcomingGuestsText; private set => SetProperty(ref _upcomingGuestsText, value); }
    public string DashboardDataStatus { get => _dashboardDataStatus; private set => SetProperty(ref _dashboardDataStatus, value); }
    public ObservableCollection<DashboardTopProduct> DashboardTopProducts { get; } = new();
    private bool _isRevenueDataEmpty = true;
    public bool IsRevenueDataEmpty { get => _isRevenueDataEmpty; private set => SetProperty(ref _isRevenueDataEmpty, value); }
    private double _revenueBar1Height = 2, _revenueBar2Height = 2, _revenueBar3Height = 2, _revenueBar4Height = 2, _revenueBar5Height = 2, _revenueBar6Height = 2, _revenueBar7Height = 2;
    private string _revenueDay1 = "—", _revenueDay2 = "—", _revenueDay3 = "—", _revenueDay4 = "—", _revenueDay5 = "—", _revenueDay6 = "—", _revenueDay7 = "—";
    private string _revenueAxisTop = "0", _revenueAxis75 = "0", _revenueAxis50 = "0", _revenueAxis25 = "0";
    public double RevenueBar1Height { get => _revenueBar1Height; private set => SetProperty(ref _revenueBar1Height, value); }
    public double RevenueBar2Height { get => _revenueBar2Height; private set => SetProperty(ref _revenueBar2Height, value); }
    public double RevenueBar3Height { get => _revenueBar3Height; private set => SetProperty(ref _revenueBar3Height, value); }
    public double RevenueBar4Height { get => _revenueBar4Height; private set => SetProperty(ref _revenueBar4Height, value); }
    public double RevenueBar5Height { get => _revenueBar5Height; private set => SetProperty(ref _revenueBar5Height, value); }
    public double RevenueBar6Height { get => _revenueBar6Height; private set => SetProperty(ref _revenueBar6Height, value); }
    public double RevenueBar7Height { get => _revenueBar7Height; private set => SetProperty(ref _revenueBar7Height, value); }
    public string RevenueDay1 { get => _revenueDay1; private set => SetProperty(ref _revenueDay1, value); }
    public string RevenueDay2 { get => _revenueDay2; private set => SetProperty(ref _revenueDay2, value); }
    public string RevenueDay3 { get => _revenueDay3; private set => SetProperty(ref _revenueDay3, value); }
    public string RevenueDay4 { get => _revenueDay4; private set => SetProperty(ref _revenueDay4, value); }
    public string RevenueDay5 { get => _revenueDay5; private set => SetProperty(ref _revenueDay5, value); }
    public string RevenueDay6 { get => _revenueDay6; private set => SetProperty(ref _revenueDay6, value); }
    public string RevenueDay7 { get => _revenueDay7; private set => SetProperty(ref _revenueDay7, value); }
    public string RevenueAxisTop { get => _revenueAxisTop; private set => SetProperty(ref _revenueAxisTop, value); }
    public string RevenueAxis75 { get => _revenueAxis75; private set => SetProperty(ref _revenueAxis75, value); }
    public string RevenueAxis50 { get => _revenueAxis50; private set => SetProperty(ref _revenueAxis50, value); }
    public string RevenueAxis25 { get => _revenueAxis25; private set => SetProperty(ref _revenueAxis25, value); }
    private string _kitchenDataStatus = "Kitchen tickets will load from the restaurant API.";
    private int _kotPageNumber = 1;
    private bool _hasMoreKitchenTickets;
    public string KitchenDataStatus { get => _kitchenDataStatus; private set => SetProperty(ref _kitchenDataStatus, value); }

    private async Task LoadDashboardAnalyticsAsync()
    {
        DashboardTopProducts.Clear();
        for (var index = 0; index < 7; index++)
        {
            SetRevenueBar(index, 2d);
            SetRevenueDay(index, "—");
        }
        RevenueAxisTop = RevenueAxis75 = RevenueAxis50 = RevenueAxis25 = "0";
        try
        {
            var api = new AuthService();
            var from = DateTime.Today.AddDays(-6);
            var to = DateTime.Today;

            var sales = await api.GetDashboardSalesAsync(from, to);
            IsRevenueDataEmpty = sales is null || !sales.Any(point => point.GrossSales > 0);
            var dailySales = Enumerable.Range(0, 7)
                .Select(offset => from.AddDays(offset))
                .Select(day => new
                {
                    Date = day,
                    Amount = (sales ?? Enumerable.Empty<DashboardSalesPoint>())
                        .Where(point => point.SaleDate.Date == day.Date)
                        .Sum(point => point.GrossSales)
                })
                .ToList();

            var maxSales = (double)dailySales.Max(point => point.Amount);
            var axisMax = maxSales <= 0 ? 1d : Math.Ceiling(maxSales / 1000d) * 1000d;
            var heights = dailySales
                .Select(point => maxSales <= 0 ? 2d : Math.Max(2d, (double)point.Amount / axisMax * 145d))
                .ToArray();

            for (var index = 0; index < dailySales.Count; index++)
            {
                SetRevenueBar(index, heights[index]);
                SetRevenueDay(index, dailySales[index].Date.ToString("ddd"));
            }

            RevenueAxisTop = axisMax.ToString("N0");
            RevenueAxis75 = (axisMax * .75d).ToString("N0");
            RevenueAxis50 = (axisMax * .50d).ToString("N0");
            RevenueAxis25 = (axisMax * .25d).ToString("N0");

            var topProducts = await api.GetDashboardTopProductsAsync(from, to);
            DashboardTopProducts.Clear();
            foreach (var product in topProducts
                .OrderByDescending(item => item.QuantitySold)
                .ThenByDescending(item => item.Sales)
                .Take(10))
            {
                DashboardTopProducts.Add(product);
            }

            DashboardDataStatus = "Live dashboard KPIs, 7-day revenue chart and popular products loaded from the selected restaurant.";
        }
        catch
        {
            DashboardTopProducts.Clear();
            IsRevenueDataEmpty = true;
            for (var index = 0; index < 7; index++)
            {
                SetRevenueBar(index, 2d);
                SetRevenueDay(index, "—");
            }
            RevenueAxisTop = RevenueAxis75 = RevenueAxis50 = RevenueAxis25 = "0";
            DashboardDataStatus = "No revenue chart or popular product data available. Check API/database connection.";
        }
    }

    private void SetRevenueBar(int index, double height)
    {
        switch (index)
        {
            case 0: RevenueBar1Height = height; break;
            case 1: RevenueBar2Height = height; break;
            case 2: RevenueBar3Height = height; break;
            case 3: RevenueBar4Height = height; break;
            case 4: RevenueBar5Height = height; break;
            case 5: RevenueBar6Height = height; break;
            case 6: RevenueBar7Height = height; break;
        }
    }

    private void SetRevenueDay(int index, string day)
    {
        switch (index)
        {
            case 0: RevenueDay1 = day; break;
            case 1: RevenueDay2 = day; break;
            case 2: RevenueDay3 = day; break;
            case 3: RevenueDay4 = day; break;
            case 4: RevenueDay5 = day; break;
            case 5: RevenueDay6 = day; break;
            case 6: RevenueDay7 = day; break;
        }
    }

    private async Task LoadDashboardSummaryAsync()
    {
        try
        {
            var api = new AuthService();
            var summary = await api.GetDashboardSummaryAsync();
            if (summary is null) throw new InvalidOperationException("The dashboard API returned no data.");

            TodayRevenueText = $"₹{summary.TodaySales:N0}";
            ActiveOrdersText = summary.ActiveOrders.ToString();
            TodayOrdersDetailText = $"{summary.TodayOrders} orders today";
            OccupiedTablesText = $"{summary.OccupiedTables}/{summary.TotalTables}";
            AvailableTablesText = $"{summary.AvailableTables} available";
            TodayReservationsText = summary.TodayReservations.ToString();
            UpcomingGuestsText = $"{summary.UpcomingGuests} upcoming guests";
        }
        catch
        {
            TodayRevenueText = "—";
            ActiveOrdersText = "—";
            TodayOrdersDetailText = "No data available";
            OccupiedTablesText = "—";
            AvailableTablesText = "—";
            TodayReservationsText = "—";
            UpcomingGuestsText = "No data available";
            DashboardDataStatus = "Dashboard data could not be loaded. Check API/database connection.";
        }
    }

    public async Task RefreshKitchenAsync(bool preserveLoadedPages = false)
    {
        var pagesToReload = preserveLoadedPages ? Math.Max(1, _kotPageNumber) : 1;
        if (!preserveLoadedPages) _kotPageNumber = 1;
        KitchenTickets.Clear();
        HasMoreKitchenTickets = false;
        NotifyKitchenCounts();
        try
        {
            var service = new OrdersPosApiService();
            for (var pageNumber = 1; pageNumber <= pagesToReload; pageNumber++)
            {
                var result = await service.GetKitchenTicketsAsync(pageNumber, 100);
                foreach (var row in result?.Items ?? [])
                {
                    var orderType = string.IsNullOrWhiteSpace(row.OrderType) ? "Order" : row.OrderType;
                    if (!string.IsNullOrWhiteSpace(row.Location) &&
                        !row.Location.Equals(orderType, StringComparison.OrdinalIgnoreCase))
                        orderType = $"{orderType} • {row.Location}";

                    var ticketNumber = !string.IsNullOrWhiteSpace(row.TicketNumber)
                        ? row.TicketNumber
                        : $"KOT-{row.TicketId.ToString("0000")}";

                    KitchenTickets.Add(new KotTicket(
                        row.TicketId, ticketNumber, orderType, row.Items, row.Status, row.CreatedAt));
                }

                _kotPageNumber = pageNumber;
                HasMoreKitchenTickets = result?.HasMore == true;
                if (!HasMoreKitchenTickets) break;
            }

            foreach (var ticket in KitchenTickets)
                ticket.RefreshAge();

            KitchenDataStatus = $"Live kitchen board • {KitchenTickets.Count} ticket(s) synced from the database.";
            NotifyKitchenCounts();
        }
        catch (Exception ex)
        {
            KitchenDataStatus = "Kitchen ticket refresh failed. " + ex.Message;
            NotifyKitchenCounts();
        }
    }

    private async Task LoadMoreKitchenTicketsAsync()
    {
        if (!HasMoreKitchenTickets) return;
        var nextPage = _kotPageNumber + 1;
        try
        {
            var result = await new OrdersPosApiService().GetKitchenTicketsAsync(nextPage, 100);
            foreach (var row in result?.Items ?? [])
            {
                var orderType = string.IsNullOrWhiteSpace(row.OrderType) ? "Order" : row.OrderType;
                if (!string.IsNullOrWhiteSpace(row.Location) &&
                    !row.Location.Equals(orderType, StringComparison.OrdinalIgnoreCase))
                    orderType = $"{orderType} • {row.Location}";

                var ticketNumber = !string.IsNullOrWhiteSpace(row.TicketNumber)
                    ? row.TicketNumber
                    : $"KOT-{row.TicketId.ToString("0000")}";

                KitchenTickets.Add(new KotTicket(
                    row.TicketId, ticketNumber, orderType, row.Items, row.Status, row.CreatedAt));
            }

            _kotPageNumber = nextPage;
            HasMoreKitchenTickets = result?.HasMore == true;
            foreach (var ticket in KitchenTickets)
                ticket.RefreshAge();
            KitchenDataStatus = $"Live kitchen board • {KitchenTickets.Count} ticket(s) loaded.";
            NotifyKitchenCounts();
        }
        catch (Exception ex)
        {
            KitchenDataStatus = "Unable to load more kitchen tickets. " + ex.Message;
        }
    }

    private async Task AdvanceKotAsync(KotTicket? ticket)
    {
        if (ticket is null || !ticket.CanAdvance) return;

        var nextStatus = ticket.Status switch
        {
            "New" => "Preparing",
            "Preparing" => "Ready",
            "Ready" => "Served",
            _ => null
        };
        if (nextStatus is null) return;

        try
        {
            await new OrdersPosApiService().UpdateKitchenTicketStatusAsync(ticket.TicketId, nextStatus);
            await RefreshKitchenAsync();
        }
        catch (Exception ex)
        {
            KitchenDataStatus = $"Ticket {ticket.TicketNumber} was not updated: {ex.Message}";
        }
    }

    private async Task CancelKotAsync(KotTicket? ticket)
    {
        if (ticket is null || !ticket.CanCancel) return;
        try
        {
            await new OrdersPosApiService().UpdateKitchenTicketStatusAsync(ticket.TicketId, "Cancelled");
            await RefreshKitchenAsync();
        }
        catch (Exception ex)
        {
            KitchenDataStatus = $"Ticket {ticket.TicketNumber} could not be cancelled: {ex.Message}";
        }
    }

    private void NotifyKitchenCounts()
    {
        OnPropertyChanged(nameof(NewKotCount));
        OnPropertyChanged(nameof(PreparingKotCount));
        OnPropertyChanged(nameof(ReadyKotCount));
        OnPropertyChanged(nameof(ServedKotCount));
    }

    public ObservableCollection<TableRecord> Tables { get; }
    public ObservableCollection<TableRecord> VisibleTables { get; }
    public ObservableCollection<FloorRecord> Floors { get; }
    public ObservableCollection<string> FloorFilterOptions { get; }
    public bool IsTableListEmpty => VisibleTables.Count == 0;
    public bool IsFloorListEmpty => Floors.Count == 0;
    public bool ShowFloorFilter => Floors.Count >= 2;

    public string SelectedFloorFilter
    {
        get => _selectedFloorFilter;
        set { if (SetProperty(ref _selectedFloorFilter, value)) RefreshVisibleTables(); }
    }

    public void LoadFloorTableData(IEnumerable<FloorApiModel> floors, IEnumerable<TableApiModel> tables)
    {
        Floors.Clear();
        Tables.Clear();

        foreach (var floor in floors.Where(f => f.FloorId != 0 && !string.IsNullOrWhiteSpace(f.Name)))
            Floors.Add(new FloorRecord(floor.FloorId, floor.Name));

        foreach (var table in tables.Where(t => t.TableId != 0 && t.FloorId != 0))
        {
            var floorName = Floors.FirstOrDefault(f => f.Id == table.FloorId)?.Name ?? table.FloorName;
            Tables.Add(new TableRecord(table.TableId, table.Name, table.Seats, table.Status, 0,
                "₹ 0.00", table.Status == "Available" ? "Ready for guests" : table.Status, floorName));
        }

        RefreshFloorFilterOptions();
        NotifyTableCounts();
    }

    public bool AddFloor(int id, string name)
    {
        var normalized = name?.Trim() ?? "";
        if (id == 0 || normalized.Length == 0 ||
            Floors.Any(f => f.Name.Equals(normalized, StringComparison.OrdinalIgnoreCase))) return false;
        Floors.Add(new FloorRecord(id, normalized));
        RefreshFloorFilterOptions();
        return true;
    }

    public bool UpdateFloor(FloorRecord floor, string name)
    {
        var normalized = name?.Trim() ?? "";
        if (normalized.Length == 0 || Floors.Any(f => !ReferenceEquals(f, floor) && f.Name.Equals(normalized, StringComparison.OrdinalIgnoreCase))) return false;
        var old = floor.Name;
        floor.Name = normalized;
        foreach (var table in Tables.Where(t => t.FloorName == old)) table.FloorName = normalized;
        RefreshFloorFilterOptions();
        RefreshVisibleTables();
        return true;
    }

    public bool DeleteFloor(FloorRecord floor)
    {
        if (Floors.Count <= 1 || Tables.Any(t => t.FloorName == floor.Name)) return false;
        Floors.Remove(floor);
        if (SelectedFloorFilter == floor.Name) SelectedFloorFilter = "All Floors";
        RefreshFloorFilterOptions();
        return true;
    }

    public bool AddTable(int id, string name, int seats, string floor)
    {
        var normalized = name?.Trim() ?? "";
        if (id == 0 || normalized.Length == 0 || seats < 1 ||
            Tables.Any(t => t.Name.Equals(normalized, StringComparison.OrdinalIgnoreCase)) ||
            !Floors.Any(f => f.Name == floor)) return false;
        Tables.Add(new TableRecord(id, normalized, seats, "Available", 0, "₹ 0.00", "Ready for guests", floor));
        NotifyTableCounts();
        return true;
    }

    public bool UpdateTable(TableRecord table, string name, int seats, string floor)
    {
        var normalized = name?.Trim() ?? "";
        if (normalized.Length == 0 || seats < 1 ||
            Tables.Any(t => !ReferenceEquals(t, table) && t.Name.Equals(normalized, StringComparison.OrdinalIgnoreCase)) ||
            !Floors.Any(f => f.Name == floor)) return false;
        table.UpdateDetails(normalized, seats, floor);
        OnPropertyChanged(nameof(TotalSeatCapacity));
        RefreshVisibleTables();
        return true;
    }

    public void DeleteTable(TableRecord table)
    {
        Tables.Remove(table);
        NotifyTableCounts();
    }

    private void RefreshFloorFilterOptions()
    {
        var selected = SelectedFloorFilter;
        FloorFilterOptions.Clear();
        FloorFilterOptions.Add("All Floors");
        foreach (var floor in Floors) FloorFilterOptions.Add(floor.Name);
        if (!FloorFilterOptions.Contains(selected)) _selectedFloorFilter = "All Floors";
        OnPropertyChanged(nameof(SelectedFloorFilter));
        RefreshVisibleTables();
    }

    private void RefreshVisibleTables()
    {
        if (VisibleTables == null) return;

        var selected = _selectedFloorFilter;
        var filtered = selected == "All Floors"
            ? Tables.ToList()
            : Tables.Where(t => t.FloorName == selected).ToList();

        // Diff by stable table ID. Avoid Clear()+re-add because BindableLayout
        // would recreate every card and visibly resize/reflow during API refresh.
        for (var targetIndex = 0; targetIndex < filtered.Count; targetIndex++)
        {
            var target = filtered[targetIndex];

            if (targetIndex < VisibleTables.Count &&
                VisibleTables[targetIndex].Id == target.Id)
                continue;

            var existingIndex = -1;
            for (var searchIndex = targetIndex + 1; searchIndex < VisibleTables.Count; searchIndex++)
            {
                if (VisibleTables[searchIndex].Id == target.Id)
                {
                    existingIndex = searchIndex;
                    break;
                }
            }

            if (existingIndex >= 0)
            {
                var existing = VisibleTables[existingIndex];
                VisibleTables.RemoveAt(existingIndex);
                VisibleTables.Insert(targetIndex, existing);
            }
            else
            {
                VisibleTables.Insert(targetIndex, target);
            }
        }

        while (VisibleTables.Count > filtered.Count)
            VisibleTables.RemoveAt(VisibleTables.Count - 1);

        OnPropertyChanged(nameof(IsTableListEmpty));
    }
    public ObservableCollection<OrderRecord> Orders { get; }

    public string SearchText { get => _searchText; set => SetProperty(ref _searchText, value); }

    public string SelectedSection
    {
        get => _selectedSection;
        private set
        {
            if (SetProperty(ref _selectedSection, value))
            {
                OnPropertyChanged(nameof(SectionTitle));
                OnPropertyChanged(nameof(SectionDescription));
                OnPropertyChanged(nameof(IsDashboardSection));
                OnPropertyChanged(nameof(IsOtherSection));
                OnPropertyChanged(nameof(IsTablesSection));
                OnPropertyChanged(nameof(IsFloorTablesSection));
                OnPropertyChanged(nameof(IsOrdersSection));
                OnPropertyChanged(nameof(IsSettingsSection));
                OnPropertyChanged(nameof(IsSubscriptionSection));
                OnPropertyChanged(nameof(IsHelpSupportSection));
                OnPropertyChanged(nameof(IsSelfServiceSection));
                OnPropertyChanged(nameof(IsKotSection));
                OnPropertyChanged(nameof(IsReservationsSection));
                OnPropertyChanged(nameof(IsSalesBillsSection));
                OnPropertyChanged(nameof(IsReportsSection));
                OnPropertyChanged(nameof(IsPosBillingSection));
                OnPropertyChanged(nameof(IsMenuManagementSection));
                OnPropertyChanged(nameof(IsStoreGodownSection));
            }
        }
    }

    public string SectionTitle => SelectedSection switch
    {
        "Dashboard" => "Business Dashboard",
        "Tables" => "Table Dashboard",
        "Self Service" => "Self Services",
        "KOT" => "KOT (Kitchen)",
        "Reservations" => "Reservation",
        "Sales / Bills" => "Sale/Billing",
        "Store / Godown" => "Stock & Inventory",
        "Floors and Tables" => "Floor & Management",
        _ => SelectedSection
    };
    public string SectionDescription => Descriptions.TryGetValue(SelectedSection, out var value) ? value : "Restaurant workspace";
    public bool IsDashboardSection => SelectedSection.Equals("Dashboard", StringComparison.OrdinalIgnoreCase);
    public bool IsTablesSection => SelectedSection.Equals("Tables", StringComparison.OrdinalIgnoreCase);
    public bool IsFloorTablesSection => SelectedSection.Equals("Floors and Tables", StringComparison.OrdinalIgnoreCase);
    public bool IsOrdersSection => SelectedSection.Equals("Orders", StringComparison.OrdinalIgnoreCase);
    public bool IsSettingsSection => SelectedSection.Equals("Settings", StringComparison.OrdinalIgnoreCase);
    public bool IsSubscriptionSection => SelectedSection.Equals("Subscription", StringComparison.OrdinalIgnoreCase);
    public bool IsHelpSupportSection => SelectedSection.Equals("Help Support", StringComparison.OrdinalIgnoreCase);
    public bool IsSelfServiceSection => SelectedSection.Equals("Self Service", StringComparison.OrdinalIgnoreCase);
    public bool IsKotSection => SelectedSection.Equals("KOT", StringComparison.OrdinalIgnoreCase);
    public bool IsReservationsSection => SelectedSection.Equals("Reservations", StringComparison.OrdinalIgnoreCase);
    public bool IsSalesBillsSection => SelectedSection.Equals("Sales / Bills", StringComparison.OrdinalIgnoreCase);
    public bool IsReportsSection => SelectedSection.Equals("Reports", StringComparison.OrdinalIgnoreCase);
    public bool IsPosBillingSection => SelectedSection.Equals("POS Billing", StringComparison.OrdinalIgnoreCase);
    public bool IsMenuManagementSection => SelectedSection.Equals("Menu Management", StringComparison.OrdinalIgnoreCase);
    public bool IsStoreGodownSection => SelectedSection.Equals("Store / Godown", StringComparison.OrdinalIgnoreCase);
    public bool IsOtherSection => !IsDashboardSection && !IsTablesSection && !IsFloorTablesSection && !IsOrdersSection && !IsSettingsSection && !IsSubscriptionSection && !IsHelpSupportSection && !IsSelfServiceSection && !IsKotSection && !IsReservationsSection && !IsSalesBillsSection && !IsReportsSection && !IsPosBillingSection && !IsMenuManagementSection && !IsStoreGodownSection;

    public int TotalFloorCount => Floors.Count;
    public int TotalManagedTableCount => Tables.Count;
    public int TotalSeatCapacity => Tables.Sum(t => t.Seats);
    public int AvailableTableCount => Tables.Count(t => t.Status == "Available");
    public int ReservedTableCount => Tables.Count(t => t.Status == "Reserved");
    public int ActiveTableCount => Tables.Count(t => t.Status is "Occupied" or "Order Placed" or "Preparing" or "Ready" or "Served" or "Dining" or "Bill Pending");
    public int ReadyTableCount => Tables.Count(t => t.Status == "Ready");
    public int TotalOrderCount => Orders.Count;
    public int ActiveOrderCount => Orders.Count(o => o.Status != "Completed" && o.Status != "Cancelled");
    public int CompletedOrderCount => Orders.Count(o => o.Status == "Completed");

    public Func<string, Task>? TableActionRequested { get; set; }
    public Func<Task>? AddReservationRequested { get; set; }
    public Func<Task>? NotificationRequested { get; set; }

    private async Task ExecuteTableActionAsync(string? tableId)
    {
        if (string.IsNullOrWhiteSpace(tableId) || TableActionRequested is null) return;
        await TableActionRequested(tableId);
    }

    private async Task ExecuteAddReservationAsync()
    {
        if (AddReservationRequested is not null) await AddReservationRequested();
    }

    private async Task ExecuteNotificationAsync()
    {
        if (NotificationRequested is not null) await NotificationRequested();
    }

    public ICommand LogoutCommand { get; }
    public ICommand NavigateCommand { get; }
    public ICommand TableActionCommand { get; }
    public ICommand AddReservationCommand { get; }
    public ICommand SupportCommand { get; }
    public ICommand NotificationCommand { get; }
    public ICommand AddToCartCommand { get; }
    public ICommand AddTableOrderItemCommand { get; }
    public ICommand IncreaseTableOrderQuantityCommand { get; }
    public ICommand DecreaseTableOrderQuantityCommand { get; }
    public ICommand RemoveTableOrderItemCommand { get; }
    public ICommand AddPosToCartCommand { get; }
    public ICommand RemovePosCartLineCommand { get; }
    public ICommand IncreasePosQuantityCommand { get; }
    public ICommand DecreasePosQuantityCommand { get; }
    public ICommand RemoveCartLineCommand { get; }
    public ICommand IncreaseSelfServiceQuantityCommand { get; }
    public ICommand DecreaseSelfServiceQuantityCommand { get; }
    public ICommand AdvanceKotCommand { get; }
    public ICommand CancelKotCommand { get; }
    public ICommand RefreshKitchenCommand { get; }
    public ICommand LoadMoreKitchenTicketsCommand { get; }
    public ICommand ViewBillCommand { get; }
    public ObservableCollection<ReservationRecord> Reservations { get; }
    public ObservableCollection<BillRecord> Bills { get; }
    public ReservationRecord? SelectedReservation { get; private set; }
    public BillRecord? SelectedBill { get => _selectedBill; private set => SetProperty(ref _selectedBill, value); }
    private BillRecord? _selectedBill;
    public int TodayReservationCount => Reservations.Count(r => r.ReservationDate.Date == DateTime.Today && r.Status != "Canceled" && r.Status != "Cancelled");
    public int PendingReservationCount => Reservations.Count(r => r.Status == "Pending");
    public int ConfirmedReservationCount => Reservations.Count(r => r.Status == "Confirmed");
    public decimal TotalSales => Bills.Where(b => b.Status == "Paid").Sum(b => b.Amount);
    public string TotalSalesText => $"₹{TotalSales:N0}";
    private decimal _reportRevenue;
    private decimal _reportOutstanding;
    private decimal _reportTaxAmount;
    private decimal _reportDiscounts;
    private int _reportPaidBills, _reportUnpaidBills, _reportOrderCount, _reportCompletedOrders, _reportOpenOrders, _reportCancelledOrders, _reportReservations;
    private string _reportLoadStatus = "Reports have not been loaded yet.";
    public string ReportPeriod { get => _reportPeriod; set { if (SetProperty(ref _reportPeriod, value)) NotifyReportSummary(); } }
    public IReadOnlyList<string> ReportPeriodOptions { get; } = new[] { "Today", "Last 7 Days", "Last 30 Days", "This Month" };
    public string ReportLoadStatus { get => _reportLoadStatus; private set => SetProperty(ref _reportLoadStatus, value); }
    public ObservableCollection<ReportPaymentRow> ReportPayments { get; } = new();
    public ObservableCollection<ReportOrderStatusRow> ReportOrderStatuses { get; } = new();
    public ObservableCollection<ReportStaffPerformanceRow> ReportStaffPerformance { get; } = new();
    public decimal ReportRevenue => _reportRevenue;
    public string ReportRevenueText => $"₹{ReportRevenue:N0}";
    public decimal ReportOutstanding => _reportOutstanding;
    public decimal ReportTaxAmount => _reportTaxAmount;
    public string ReportTaxAmountText => $"₹{ReportTaxAmount:N0}";
    public decimal ReportDiscounts => _reportDiscounts;
    public string ReportDiscountsText => $"₹{ReportDiscounts:N0}";
    public string ReportOutstandingText => $"₹{ReportOutstanding:N0}";
    public int ReportPaidBills => _reportPaidBills;
    public int ReportUnpaidBills => _reportUnpaidBills;
    public int ReportOrderCount => _reportOrderCount;
    public int ReportCompletedOrders => _reportCompletedOrders;
    public int ReportOpenOrders => _reportOpenOrders;
    public int ReportCancelledOrders => _reportCancelledOrders;
    public int ReportReservations => _reportReservations;
    public int ReportTotalBills => ReportPaidBills + ReportUnpaidBills;
    public string ReportAverageBillText => ReportPaidBills == 0 ? "₹0" : $"₹{ReportRevenue / ReportPaidBills:N0}";
    public decimal ReportCashSales => ReportPayments.Where(p => p.PaymentMethod.Equals("Cash", StringComparison.OrdinalIgnoreCase)).Sum(p => p.TotalAmount);
    public decimal ReportUpiSales => ReportPayments.Where(p => p.PaymentMethod.Equals("UPI", StringComparison.OrdinalIgnoreCase)).Sum(p => p.TotalAmount);
    public decimal ReportOtherPaymentSales => ReportPayments.Where(p => !p.PaymentMethod.Equals("Cash", StringComparison.OrdinalIgnoreCase) && !p.PaymentMethod.Equals("UPI", StringComparison.OrdinalIgnoreCase)).Sum(p => p.TotalAmount);
    public string ReportCashSalesText => $"₹{ReportCashSales:N0}";
    public string ReportUpiSalesText => $"₹{ReportUpiSales:N0}";
    public string ReportOtherPaymentSalesText => $"₹{ReportOtherPaymentSales:N0}";
    public (DateTime From, DateTime To) GetReportDateRange()
    {
        var today = DateTime.Today;
        return ReportPeriod switch
        {
            "Last 7 Days" => (today.AddDays(-6), today),
            "Last 30 Days" => (today.AddDays(-29), today),
            "This Month" => (new DateTime(today.Year, today.Month, 1), today),
            _ => (today, today)
        };
    }
    public void ApplyReportData(ReportsSummary? summary, IEnumerable<ReportPaymentRow> payments, IEnumerable<ReportOrderStatusRow> statuses, IEnumerable<ReportStaffPerformanceRow> staff)
    {
        _reportRevenue = summary?.PaidRevenue ?? 0;
        _reportOutstanding = summary?.OutstandingAmount ?? 0;
        _reportTaxAmount = summary?.TaxAmount ?? 0;
        _reportDiscounts = summary?.Discounts ?? 0;
        _reportPaidBills = summary?.PaidBills ?? 0;
        _reportUnpaidBills = summary?.UnpaidBills ?? 0;
        _reportOrderCount = summary?.TotalOrders ?? 0;
        _reportCompletedOrders = summary?.CompletedOrders ?? 0;
        _reportOpenOrders = summary?.OpenOrders ?? 0;
        _reportCancelledOrders = summary?.CancelledOrders ?? 0;
        _reportReservations = summary?.Reservations ?? 0;
        ReportPayments.Clear(); foreach (var item in payments) ReportPayments.Add(item);
        ReportOrderStatuses.Clear(); foreach (var item in statuses) ReportOrderStatuses.Add(item);
        ReportStaffPerformance.Clear(); foreach (var item in staff) ReportStaffPerformance.Add(item);
        NotifyReportSummary();
        var range = GetReportDateRange();
        ReportLoadStatus = $"Live database data • {range.From:dd MMM yyyy} – {range.To:dd MMM yyyy}";
    }
    public void SetReportLoadStatus(string message) => ReportLoadStatus = message;

    public int PaidBillCount => Bills.Count(b => b.Status == "Paid");
    public int UnpaidBillCount => Bills.Count(b => b.Status == "Unpaid");
    public ObservableCollection<MenuProduct> SelfServiceProducts { get; }
    public ObservableCollection<MenuProduct> FilteredSelfServiceProducts { get; }
    private string _tableOrderSearchText = "";
    public string TableOrderSearchText
    {
        get => _tableOrderSearchText;
        set { if (SetProperty(ref _tableOrderSearchText, value)) FilterSelfServiceProducts(); }
    }
    public string SelfServiceSearchText
    {
        get => _selfServiceSearchText;
        set { if (SetProperty(ref _selfServiceSearchText, value)) FilterSelfServiceProducts(); }
    }
    public string SelectedSelfServiceCategory
    {
        get => _selectedSelfServiceCategory;
        set { if (SetProperty(ref _selectedSelfServiceCategory, value ?? "All categories")) FilterSelfServiceProducts(); }
    }
    public decimal SelfServiceSubtotal => SelfServiceCart.Sum(x => x.LineTotal);
    public decimal SelfServiceTax => Math.Round(SelfServiceSubtotal * 0.05m, 2);
    public decimal SelfServiceTotal => SelfServiceSubtotal + SelfServiceTax;
    public string SelfServiceSubtotalText => $"₹{SelfServiceSubtotal:N2}";
    public string SelfServiceTaxText => $"₹{SelfServiceTax:N2}";
    public string SelfServiceTotalText => $"₹{SelfServiceTotal:N2}";

    public void FilterSelfServiceProducts()
    {
        var query = (SelfServiceSearchText ?? "").Trim();
        var matches = SelfServiceProducts.Where(p =>
            (string.IsNullOrWhiteSpace(query) || p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || p.Category.Contains(query, StringComparison.OrdinalIgnoreCase)) &&
            (SelectedSelfServiceCategory == "All categories" ||
                p.Category.Equals(SelectedSelfServiceCategory, StringComparison.OrdinalIgnoreCase)));
        FilteredSelfServiceProducts.Clear();
        foreach (var product in matches) FilteredSelfServiceProducts.Add(product);
    }
    public ObservableCollection<MenuProduct> MenuManagementProducts { get; }
    public ObservableCollection<MenuProduct> FilteredMenuProducts { get; }
    public ObservableCollection<string> MenuCategories { get; }
    public string MenuLoadStatus { get => _menuLoadStatus; private set => SetProperty(ref _menuLoadStatus, value); }
    public string MenuSearchText
    {
        get => _menuSearchText;
        set { if (SetProperty(ref _menuSearchText, value ?? "")) RefreshFilteredMenuProducts(); }
    }
    public string SelectedMenuCategory
    {
        get => _selectedMenuCategory;
        set { if (SetProperty(ref _selectedMenuCategory, value ?? "All categories")) RefreshFilteredMenuProducts(); }
    }
    public string MenuAvailabilityFilter
    {
        get => _menuAvailabilityFilter;
        set { if (SetProperty(ref _menuAvailabilityFilter, value ?? "All dishes")) RefreshFilteredMenuProducts(); }
    }
    public int MenuTotalCount => MenuManagementProducts.Count;
    public bool MenuEmpty => MenuManagementProducts.Count == 0;
    public bool MenuFilterEmpty => MenuManagementProducts.Count > 0 && FilteredMenuProducts.Count == 0;
    public int MenuAvailableCount => MenuManagementProducts.Count(p => p.IsAvailable);
    public int MenuUnavailableCount => MenuManagementProducts.Count(p => !p.IsAvailable);
    public int MenuCategoryCount => MenuManagementProducts.Select(p => p.Category).Distinct(StringComparer.OrdinalIgnoreCase).Count();

    public void SetMenuProducts(IEnumerable<MenuProduct> products)
    {
        MenuManagementProducts.Clear();
        foreach (var product in products) MenuManagementProducts.Add(product);
        OnPropertyChanged(nameof(MenuTotalCount));
        OnPropertyChanged(nameof(MenuEmpty));
        OnPropertyChanged(nameof(MenuAvailableCount));
        OnPropertyChanged(nameof(MenuUnavailableCount));
        OnPropertyChanged(nameof(MenuCategoryCount));
        RefreshFilteredMenuProducts();
    }

    public void SetMenuCategories(IEnumerable<string> categories)
    {
        MenuCategories.Clear();
        MenuCategories.Add("All categories");
        foreach (var category in categories.Where(c => !string.IsNullOrWhiteSpace(c))
                     .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c))
            MenuCategories.Add(category);
        if (!MenuCategories.Contains(SelectedMenuCategory))
            SelectedMenuCategory = "All categories";
        OnPropertyChanged(nameof(MenuCategoryCount));
    }

    public void SetMenuLoadStatus(string status) => MenuLoadStatus = status;

    private void RefreshFilteredMenuProducts()
    {
        if (FilteredMenuProducts == null || MenuManagementProducts == null) return;
        var search = MenuSearchText.Trim();
        var category = SelectedMenuCategory;
        var filtered = MenuManagementProducts.Where(p =>
            (category == "All categories" || p.Category.Equals(category, StringComparison.OrdinalIgnoreCase)) &&
            (MenuAvailabilityFilter == "All dishes" ||
             (MenuAvailabilityFilter == "Available" && p.IsAvailable) ||
             (MenuAvailabilityFilter == "Unavailable" && !p.IsAvailable)) &&
            (string.IsNullOrWhiteSpace(search) ||
             p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
             p.Category.Contains(search, StringComparison.OrdinalIgnoreCase) ||
             p.Description.Contains(search, StringComparison.OrdinalIgnoreCase))).ToList();
        FilteredMenuProducts.Clear();
        foreach (var product in filtered) FilteredMenuProducts.Add(product);
        OnPropertyChanged(nameof(MenuFilterEmpty));
    }
    private TableRecord? _selectedTable;
    private bool _isTableOrderPanelVisible;
    public TableRecord? SelectedTable { get => _selectedTable; private set => SetProperty(ref _selectedTable, value); }
    public bool IsTableOrderPanelVisible { get => _isTableOrderPanelVisible; set => SetProperty(ref _isTableOrderPanelVisible, value); }
    public ObservableCollection<CartLine> TableOrderCart { get; }
    public decimal TableOrderSubtotal => TableOrderCart.Sum(x => x.LineTotal);
    public string TableOrderSubtotalText => $"₹{TableOrderSubtotal:N2}";
    public string TableOrderCountText => $"{TableOrderCart.Sum(x => x.Quantity)} item(s)";
    public void SelectTable(TableRecord table) { SelectedTable = table; IsTableOrderPanelVisible = true; }
    public void AddTableOrderItem(MenuProduct product)
    {
        if (product is null || !product.IsAvailable) return;
        var line = TableOrderCart.FirstOrDefault(x => x.ProductName.Equals(product.Name, StringComparison.OrdinalIgnoreCase));
        if (line is null) TableOrderCart.Add(new CartLine(product.Name, product.Price));
        else line.Quantity++;
        RefreshTableOrderTotals();
    }
    public void ChangeTableOrderQuantity(CartLine line, int change)
    {
        if (line is null || !TableOrderCart.Contains(line)) return;
        if (line.Quantity + change <= 0) TableOrderCart.Remove(line);
        else line.Quantity += change;
        RefreshTableOrderTotals();
    }
    public void RemoveTableOrderItem(CartLine line) { if (line is not null) TableOrderCart.Remove(line); RefreshTableOrderTotals(); }
    public void ClearTableOrderCart() { TableOrderCart.Clear(); RefreshTableOrderTotals(); }
    private void RefreshTableOrderTotals()
    {
        OnPropertyChanged(nameof(TableOrderSubtotal));
        OnPropertyChanged(nameof(TableOrderSubtotalText));
        OnPropertyChanged(nameof(TableOrderCountText));
    }
    public ObservableCollection<CartLine> SelfServiceCart { get; }
    public ObservableCollection<MenuProduct> PosProducts { get; }
    public ObservableCollection<MenuProduct> FilteredPosProducts { get; }
    public string PosSearchText { get => _posSearchText; set { if (SetProperty(ref _posSearchText, value)) FilterPosProducts(); } }
    public ObservableCollection<CartLine> PosCart { get; }
    public decimal PosSubtotal => PosCart.Sum(x => x.LineTotal);
    public string PosSubtotalText => $"₹{PosSubtotal:N2}";
    public decimal PosDiscountPercent { get => _posDiscountPercent; set { if (SetProperty(ref _posDiscountPercent, Math.Clamp(value, 0m, 100m))) RefreshPosTotals(); } }
    public decimal PosTaxPercent { get => _posTaxPercent; set { if (SetProperty(ref _posTaxPercent, Math.Clamp(value, 0m, 100m))) RefreshPosTotals(); } }
    public string PosDiscountAmountText => $"− ₹{_posDiscountAmount:N2}";
    public string PosTaxAmountText => $"+ ₹{_posTaxAmount:N2}";
    public decimal PosGrandTotal => Math.Max(0m, PosSubtotal - _posDiscountAmount + _posTaxAmount);
    public string PosGrandTotalText => $"₹{PosGrandTotal:N2}";
    public string PosCartCountText => $"{PosCart.Sum(x => x.Quantity)} items";
    public ObservableCollection<KotTicket> KitchenTickets { get; }
    public string CartTotalText => $"Cart total: ₹{SelfServiceSubtotal:N0}";
    public int NewKotCount => KitchenTickets.Count(x => x.Status == "New");
    public int PreparingKotCount => KitchenTickets.Count(x => x.Status == "Preparing");
    public int ReadyKotCount => KitchenTickets.Count(x => x.Status == "Ready");
    public int ServedKotCount => KitchenTickets.Count(x => x.Status == "Served");
    public bool HasMoreKitchenTickets
    {
        get => _hasMoreKitchenTickets;
        private set => SetProperty(ref _hasMoreKitchenTickets, value);
    }


    private void AddPosToCart(MenuProduct? product)
    {
        if (product is null || product.ProductId <= 0) return;
        var line = PosCart.FirstOrDefault(x => x.ProductId == product.ProductId);
        if (line is null) PosCart.Add(new CartLine(product.Name, product.Price, product.ProductId));
        else line.Quantity++;
        RefreshPosTotals();
    }

    private void FilterPosProducts()
    {
        var filtered = PosProducts.Where(p =>
            string.IsNullOrWhiteSpace(PosSearchText) ||
            p.Name.Contains(PosSearchText, StringComparison.OrdinalIgnoreCase) ||
            p.Category.Contains(PosSearchText, StringComparison.OrdinalIgnoreCase)).ToList();
        FilteredPosProducts.Clear();
        foreach (var product in filtered) FilteredPosProducts.Add(product);
    }

    public void RefreshPosTotals()
    {
        var subtotal = PosCart.Sum(x => x.LineTotal);
        _posDiscountAmount = Math.Round(subtotal * PosDiscountPercent / 100m, 2);
        _posTaxAmount = Math.Round((subtotal - _posDiscountAmount) * PosTaxPercent / 100m, 2);
        OnPropertyChanged(nameof(PosSubtotal)); OnPropertyChanged(nameof(PosSubtotalText));
        OnPropertyChanged(nameof(PosDiscountAmountText)); OnPropertyChanged(nameof(PosTaxAmountText));
        OnPropertyChanged(nameof(PosGrandTotal)); OnPropertyChanged(nameof(PosGrandTotalText));
        OnPropertyChanged(nameof(PosCartCountText));
    }

    private void AddToCart(string? productName)
    {
        var product = SelfServiceProducts.FirstOrDefault(x => x.Name == productName);
        if (product == null) return;
        var line = SelfServiceCart.FirstOrDefault(x => x.ProductName == product.Name);
        if (line == null) SelfServiceCart.Add(new CartLine(product.Name, product.Price));
        else line.Quantity++;
        NotifySelfServiceCartTotals();
    }

    private void NotifySelfServiceCartTotals()
    {
        OnPropertyChanged(nameof(CartTotalText));
        OnPropertyChanged(nameof(SelfServiceSubtotalText));
        OnPropertyChanged(nameof(SelfServiceTaxText));
        OnPropertyChanged(nameof(SelfServiceTotalText));
    }

    public void ReplaceReservations(IEnumerable<ReservationRecord> reservations)
    {
        Reservations.Clear();
        foreach (var reservation in reservations.OrderByDescending(r => r.ReservationDate).ThenByDescending(r => r.ReservationTime))
            Reservations.Add(reservation);
        NotifyReservationCounts();
    }

    public void AddApiReservation(ReservationRecord reservation)
    {
        Reservations.Insert(0, reservation);
        NotifyReservationCounts();
    }

    public void ApplyReservationUpdate(ReservationRecord reservation, string guestName, string phone, DateTime date, TimeSpan time, string table, int guests)
    {
        reservation.UpdateDetails(guestName, phone, date, time, table, guests);
        NotifyReservationCounts();
    }

    public void ApplyReservationStatus(ReservationRecord reservation, string status)
    {
        reservation.SetStatus(status);
        NotifyReservationCounts();
    }

    public void RemoveReservation(ReservationRecord reservation)
    {
        Reservations.Remove(reservation);
        NotifyReservationCounts();
    }

    private void NotifyReservationCounts()
    {
        OnPropertyChanged(nameof(TodayReservationCount));
        OnPropertyChanged(nameof(PendingReservationCount));
        OnPropertyChanged(nameof(ConfirmedReservationCount));
        NotifyReportSummary();
    }

    private void NotifyReportSummary()
    {
        OnPropertyChanged(nameof(ReportRevenue)); OnPropertyChanged(nameof(ReportRevenueText));
        OnPropertyChanged(nameof(ReportOutstanding)); OnPropertyChanged(nameof(ReportOutstandingText));
        OnPropertyChanged(nameof(ReportTaxAmount)); OnPropertyChanged(nameof(ReportTaxAmountText));
        OnPropertyChanged(nameof(ReportDiscounts)); OnPropertyChanged(nameof(ReportDiscountsText));
        OnPropertyChanged(nameof(ReportPaidBills)); OnPropertyChanged(nameof(ReportUnpaidBills));
        OnPropertyChanged(nameof(ReportOrderCount)); OnPropertyChanged(nameof(ReportCompletedOrders));
        OnPropertyChanged(nameof(ReportOpenOrders)); OnPropertyChanged(nameof(ReportCancelledOrders));
        OnPropertyChanged(nameof(ReportReservations)); OnPropertyChanged(nameof(ReportAverageBillText));
        OnPropertyChanged(nameof(ReportTotalBills));
        OnPropertyChanged(nameof(ReportCashSales)); OnPropertyChanged(nameof(ReportUpiSales)); OnPropertyChanged(nameof(ReportOtherPaymentSales));
        OnPropertyChanged(nameof(ReportCashSalesText)); OnPropertyChanged(nameof(ReportUpiSalesText)); OnPropertyChanged(nameof(ReportOtherPaymentSalesText));
    }

    private void NotifySalesSummary()
    {
        OnPropertyChanged(nameof(TotalSales));
        OnPropertyChanged(nameof(TotalSalesText));
        OnPropertyChanged(nameof(PaidBillCount));
        OnPropertyChanged(nameof(UnpaidBillCount));
        NotifyReportSummary();
    }



    public void RefreshTableTimers()
    {
        foreach (var table in Tables) table.RefreshElapsed();
    }

    public string GetNextTableStatus(TableRecord table) => table.Status switch
    {
        "Available" or "Reserved" => "Order Placed",
        "Order Placed" => "Preparing",
        "Preparing" => "Ready",
        "Ready" => "Served",
        "Served" => "Dining",
        "Dining" => "Bill Pending",
        "Bill Pending" => "Available",
        "Cleaning" => "Available",
        "OutOfService" => "Available",
        "Occupied" => "Bill Pending",
        _ => "Available"
    };

    public void SetTableStatus(TableRecord table, string status)
    {
        table.SetStatus(status);
        NotifyTableCounts();
    }

    private void NotifyTableCounts()
    {
        OnPropertyChanged(nameof(AvailableTableCount));
        OnPropertyChanged(nameof(ReservedTableCount));
        OnPropertyChanged(nameof(ActiveTableCount));
        OnPropertyChanged(nameof(ReadyTableCount));
    }

    private void NotifyOrderCounts()
    {
        OnPropertyChanged(nameof(TotalOrderCount));
        OnPropertyChanged(nameof(ActiveOrderCount));
        OnPropertyChanged(nameof(CompletedOrderCount));
        NotifyReportSummary();
    }

    private void Navigate(string? section)
    {
        if (string.IsNullOrWhiteSpace(section) || !Descriptions.ContainsKey(section)) return;
        SelectedSection = section;
        // Dashboard values are populated only from API responses.
    }


}

public sealed class TableRecord : BaseViewModel
{
    private string _status;
    private string _timerText = "";
    private string _detailText;
    private string _floorName;
    private string _name;
    private int _seats;
    private DateTime _startedAt;

    public TableRecord(int id, string name, int seats, string status, int elapsedMinutes, string amount, string detail, string floorName)
    {
        Id = id;
        _name = name;
        _seats = seats;
        _floorName = floorName;
        AmountText = amount;
        _status = status;
        _detailText = detail;
        _startedAt = DateTime.Now.AddMinutes(-elapsedMinutes);
        RefreshElapsed();
    }

    public int Id { get; }
    public string Name { get => _name; private set => SetProperty(ref _name, value); }
    public int Seats { get => _seats; private set => SetProperty(ref _seats, value); }
    public string FloorName { get => _floorName; set => SetProperty(ref _floorName, value); }
    public string AmountText { get; }
    public string SeatsText => $"{Seats} seats";
    public void UpdateDetails(string name, int seats, string floor) { Name = name; Seats = seats; FloorName = floor; OnPropertyChanged(nameof(SeatsText)); }
    public void ApplyApiSnapshot(string name, int seats, string status, string detail, string floor)
    {
        UpdateDetails(name, seats, floor);
        DetailText = detail;
        if (!Status.Equals(status, StringComparison.OrdinalIgnoreCase))
        {
            Status = status;
            _startedAt = DateTime.Now;
        }
        RefreshElapsed();
    }
    public string Status { get => _status; private set { if (SetProperty(ref _status, value)) { OnPropertyChanged(nameof(StatusColor)); OnPropertyChanged(nameof(CardColor)); OnPropertyChanged(nameof(BorderBrush)); OnPropertyChanged(nameof(ActionText)); } } }
    public string TimerText { get => _timerText; private set => SetProperty(ref _timerText, value); }
    public string DetailText { get => _detailText; private set => SetProperty(ref _detailText, value); }
    public string ActionText => Status switch { "Available" => "Start Order", "Reserved" => "Seat Guest", "Order Placed" => "Send to KOT", "Preparing" => "Mark Ready", "Ready" => "Serve", "Served" => "Start Dining", "Dining" => "Request Bill", "Bill Pending" => "Checkout", _ => "Next" };
    public string StatusColor => Status switch { "Available" => "#368C55", "Reserved" => "#B17B16", "Occupied" => "#23658A", "Cleaning" => "#8A5BB5", "OutOfService" => "#B94B45", "Order Placed" => "#23658A", "Preparing" => "#8A5BB5", "Ready" => "#B45B21", "Served" or "Dining" => "#075B63", "Bill Pending" => "#B94B45", _ => "#536159" };
    public Color CardColor => Color.FromArgb(Status == "Available" ? "#FFFFFF" : Status is "Served" or "Dining" ? "#DCEEFF" : "#E5E7EB");
    public Brush BorderBrush => new SolidColorBrush(Color.FromArgb(Status == "Available" ? "#CFDADD" : Status == "Reserved" ? "#E5C86A" : "#A8D3E6"));

    public void SetStatus(string status)
    {
        Status = status;
        _startedAt = DateTime.Now;
        DetailText = status switch
        {
            "Order Placed" => "Order received • Waiting for kitchen",
            "Preparing" => "KOT sent • Kitchen preparing",
            "Ready" => "Order ready to serve",
            "Served" => "Food served to guest",
            "Dining" => "Guest is dining",
            "Bill Pending" => "Payment requested",
            "Available" => "Ready for next guest",
            _ => "Table reserved"
        };
        RefreshElapsed();
    }

    public void RefreshElapsed()
    {
        var elapsed = DateTime.Now - _startedAt;
        TimerText = Status == "Available" ? "No active order" : $"{Math.Max(0, (int)elapsed.TotalMinutes)} min • {Status}";
    }
}

public sealed class OrderRecord : BaseViewModel
{
    private string _itemSummary;
    private string _tableName;
    private int _quantity;

    public OrderRecord(string orderNumber, string itemSummary, string tableName, int quantity, string status, DateTime createdAt)
    {
        OrderNumber = orderNumber;
        _itemSummary = itemSummary;
        _tableName = tableName;
        _quantity = quantity;
        Status = status;
        CreatedAt = createdAt;
    }

    public string OrderNumber { get; }
    public string ItemSummary { get => _itemSummary; private set => SetProperty(ref _itemSummary, value); }
    public string TableName { get => _tableName; private set => SetProperty(ref _tableName, value); }
    public int Quantity { get => _quantity; private set => SetProperty(ref _quantity, value); }
    public string QuantityText => $"Qty: {Quantity}";
    public string Status { get; }
    public DateTime CreatedAt { get; }
    public string CreatedText => CreatedAt.ToString("dd MMM, hh:mm tt");

    public void Update(string item, string table, int quantity)
    {
        ItemSummary = item;
        TableName = table;
        Quantity = quantity;
        OnPropertyChanged(nameof(QuantityText));
    }
}

public sealed class FloorRecord : BaseViewModel
{
    private string _name;
    public FloorRecord(int id, string name) { Id = id; _name = name; }
    public int Id { get; }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
}


public sealed class MenuProduct
{
    public MenuProduct(string name, string category, decimal price, string description, bool isAvailable = true, bool isVeg = true, int productId = default, string? imageUrl = null, string? unit = null)
    {
        ProductId = productId; Name = name; Category = category; Price = price;
        Description = description; IsAvailable = isAvailable; IsVeg = isVeg;
        ImageUrl = imageUrl ?? string.Empty; Unit = unit ?? string.Empty;
    }
    public int ProductId { get; }
    public string Name { get; }
    public string Category { get; }
    public decimal Price { get; }
    public string PriceText => $"₹{Price:N2}";
    public string Description { get; }
    public bool IsAvailable { get; }
    public bool IsVeg { get; }
    public string ImageUrl { get; }
    public string Unit { get; }
    public string FoodTypeDotColor => IsVeg ? "#16A34A" : "#DC2626";
    public string FoodTypeText => IsVeg ? "VEG" : "NON-VEG";
    public string AvailabilityText => IsAvailable ? "Active" : "Inactive";
    public string AvailabilityTagColor => IsAvailable ? "#DCFCE7" : "#FEE2E2";
    public string AvailabilityTextColor => IsAvailable ? "#166534" : "#991B1B";
}

public sealed class CartLine : BaseViewModel
{
    private int _quantity = 1;
    public CartLine(string productName, decimal unitPrice, int productId = 0) { ProductName = productName; UnitPrice = unitPrice; ProductId = productId; }
    public int ProductId { get; }
    public string ProductName { get; }
    public decimal UnitPrice { get; }
    public int Quantity { get => _quantity; set { if (SetProperty(ref _quantity, Math.Max(1, value))) { OnPropertyChanged(nameof(LineTotal)); OnPropertyChanged(nameof(LineTotalText)); } } }
    public decimal LineTotal => UnitPrice * Quantity;
    public string LineTotalText => $"₹{LineTotal:N0}";
}

public sealed class KotTicket : BaseViewModel
{
    private string _status;
    private readonly DateTime _createdAt;
    public KotTicket(int ticketId, string ticketNumber, string orderType, string items, string status, DateTime createdAt)
    { TicketId = ticketId; TicketNumber = ticketNumber; OrderType = orderType; Items = items; _status = status; _createdAt = createdAt; }
    public int TicketId { get; }
    public string TicketNumber { get; }
    public string OrderType { get; }
    public string Items { get; }
    public DateTime CreatedAt => _createdAt;
    public string AgeText => string.Format("{0} min ago", Math.Max(0, (int)(DateTime.Now - _createdAt).TotalMinutes));
    public string Status { get => _status; private set { if (SetProperty(ref _status, value)) { OnPropertyChanged(nameof(ActionText)); OnPropertyChanged(nameof(StatusColor)); OnPropertyChanged(nameof(CanAdvance)); OnPropertyChanged(nameof(CanCancel)); } } }
    public string ActionText => Status switch { "New" => "Start Preparing", "Preparing" => "Mark Ready", "Ready" => "Mark Served", "Served" => "Served", "Cancelled" => "Cancelled", _ => "Completed" };
    public bool CanAdvance => Status is "New" or "Preparing" or "Ready";
    public bool CanCancel => Status is "New" or "Preparing" or "Ready";
    public string StatusColor => Status switch { "New" => "#B7791F", "Preparing" => "#2563A6", "Ready" => "#17804A", _ => "#64748B" };
    public void SetStatus(string status) => Status = status;
    public void Advance() { Status = Status switch { "New" => "Preparing", "Preparing" => "Ready", "Ready" => "Served", _ => "Served" }; }
    public void RefreshAge() { OnPropertyChanged(nameof(AgeText)); }
}


public sealed class ReservationRecord : BaseViewModel
{
    private string _guestName;
    private string _phone;
    private DateTime _reservationDate;
    private TimeSpan _reservationTime;
    private string _table;
    private int _guests;
    private string _status;

    public ReservationRecord(string reservationId, string guestName, string phone, DateTime reservationDate, TimeSpan reservationTime, string table, int guests, string status, int apiId = 0, int? tableId = null, string? notes = null)
    {
        ReservationId = reservationId;
        ApiId = apiId;
        TableId = tableId;
        Notes = notes ?? "";
        _guestName = guestName;
        _phone = phone;
        _reservationDate = reservationDate;
        _reservationTime = reservationTime;
        _table = table;
        _guests = guests;
        _status = status;
    }

    public string ReservationId { get; }
    public int ApiId { get; }
    public int? TableId { get; }
    public string Notes { get; private set; }
    public string GuestName { get => _guestName; private set => SetProperty(ref _guestName, value); }
    public string Phone { get => _phone; private set => SetProperty(ref _phone, value); }
    public DateTime ReservationDate { get => _reservationDate; private set { if (SetProperty(ref _reservationDate, value)) OnPropertyChanged(nameof(DateText)); } }
    public TimeSpan ReservationTime { get => _reservationTime; private set { if (SetProperty(ref _reservationTime, value)) OnPropertyChanged(nameof(TimeText)); } }
    public string DateText => ReservationDate.ToString("dd MMM yyyy");
    public string TimeText => DateTime.Today.Add(ReservationTime).ToString("hh:mm tt");
    public string Table { get => _table; private set => SetProperty(ref _table, value); }
    public int Guests { get => _guests; private set { if (SetProperty(ref _guests, value)) OnPropertyChanged(nameof(GuestCountText)); } }
    public string GuestCountText => $"{Guests} guests";
    public string Status { get => _status; private set { if (SetProperty(ref _status, value)) OnPropertyChanged(nameof(StatusColor)); } }
    public string StatusColor => Status switch { "Confirmed" or "Seated" or "Completed" => "#17804A", "Pending" => "#B7791F", "NoShow" => "#A56A12", _ => "#B94B45" };

    public void UpdateDetails(string guestName, string phone, DateTime date, TimeSpan time, string table, int guests, string? notes = null)
    {
        GuestName = guestName;
        Phone = phone;
        ReservationDate = date;
        ReservationTime = time;
        Table = table;
        Guests = guests;
        Notes = notes ?? "";
    }

    public void SetStatus(string status) => Status = status;
}

public sealed class BillRecord : BaseViewModel
{
    private string _status;
    public BillRecord(string invoiceNumber, string customer, string table, decimal amount, string status, DateTime createdAt,
        string paymentMethod = "Unspecified", decimal subtotal = 0m, decimal discount = 0m, decimal tax = 0m,
        decimal cashReceived = 0m, decimal change = 0m, string items = "", int apiId = 0)
    {
        InvoiceNumber = invoiceNumber; Customer = customer; Table = table; Amount = amount; _status = status; CreatedAt = createdAt;
        PaymentMethod = paymentMethod; Subtotal = subtotal == 0m ? amount : subtotal; Discount = discount; Tax = tax;
        CashReceived = cashReceived; Change = change; Items = items; ApiId = apiId;
    }
    public int ApiId { get; }
    public string InvoiceNumber { get; }
    public string Customer { get; }
    public string Table { get; }
    public decimal Amount { get; }
    public string AmountText => $"₹{Amount:N2}";
    public DateTime CreatedAt { get; }
    public string CreatedText => CreatedAt.ToString("dd MMM, hh:mm tt");
    public string PaymentMethod { get; }
    public decimal Subtotal { get; }
    public decimal Discount { get; }
    public decimal Tax { get; }
    public decimal CashReceived { get; }
    public decimal Change { get; }
    public string Items { get; }
    public string Status { get => _status; private set { if (SetProperty(ref _status, value)) { OnPropertyChanged(nameof(StatusColor)); OnPropertyChanged(nameof(CanMarkPaid)); } } }
    public bool CanMarkPaid => Status.Equals("Unpaid", StringComparison.OrdinalIgnoreCase);
    public string StatusColor => Status switch { "Paid" => "#17804A", "Cancelled" => "#B94B45", _ => "#B7791F" };
    public void SetStatus(string status) => Status = status;
}
