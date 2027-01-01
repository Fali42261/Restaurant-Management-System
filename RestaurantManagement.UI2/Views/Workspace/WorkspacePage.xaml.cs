using Microsoft.Extensions.DependencyInjection;
using RestaurantManagement.UI2.Services;
namespace RestaurantManagement.UI2;
public partial class WorkspacePage : ContentPage
{
    private readonly MainPage _dashboardPage;
    private readonly PosPage _posPage;
    private readonly KitchenPage _kitchenPage;
    private readonly SettingsPage _settingsPage;
    private readonly WorkspaceNavigationService _navigation;
    private readonly IAuthenticationService _authenticationService;
    private readonly ApiConnectivityService _apiConnectivity;
    private bool _workspaceEventsAttached;
    private readonly Dictionary<string, View> _pageContents = new();
    private static readonly IReadOnlyDictionary<string, string> PageTitles = new Dictionary<string, string>
    {
        ["Dashboard"] = "Dashboard", ["Table Dashboard"] = "Table Dashboard",
        ["POS"] = "POS", ["Kitchen"] = "Kitchen", ["Orders"] = "Orders",
        ["Menu Management"] = "Menu Management", ["Staff Management"] = "Staff Management",
        ["Reports & Analytics"] = "Reports & Analytics", ["Settings"] = "Settings",
        ["Help & Support"] = "Help & Support"
    };
    public WorkspacePage(IServiceProvider services, WorkspaceNavigationService navigation, IAuthenticationService authenticationService, ApiConnectivityService apiConnectivity)
    {
        InitializeComponent();
        _navigation = navigation; _authenticationService = authenticationService; _apiConnectivity = apiConnectivity;
        _dashboardPage = services.GetRequiredService<MainPage>();
        _posPage = services.GetRequiredService<PosPage>();
        _kitchenPage = services.GetRequiredService<KitchenPage>();
        _settingsPage = services.GetRequiredService<SettingsPage>();
        CapturePageContent("Dashboard", _dashboardPage); CapturePageContent("POS", _posPage);
        foreach (var name in new[] { "Table Dashboard", "Orders", "Menu Management", "Staff Management", "Reports & Analytics", "Help & Support" })
            _pageContents[name] = CreatePlaceholder(name);
        CapturePageContent("Kitchen", _kitchenPage); CapturePageContent("Settings", _settingsPage);
        DateLabel.Text = DateTime.Now.ToString("dddd, d MMMM yyyy");
        UpdateConnectionBadge(_apiConnectivity.IsOnline);
        _ = LoadProfileAsync(); ShowPage("Dashboard");
    }

    private static View CreatePlaceholder(string title) => new Grid
    {
        Padding = new Thickness(24),
        Children =
        {
            new Border
            {
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Start,
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E2E8F0"),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Padding = 22,
                Content = new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new Label { Text = title, FontSize = 18, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0F172A") },
                        new Label { Text = "This module is not available yet.", FontSize = 13, TextColor = Color.FromArgb("#64748B") }
                    }
                }
            }
        }
    };
    private void CapturePageContent(string key, ContentPage page)
    {
        var content = page.Content ?? throw new InvalidOperationException($"{key} page has no content.");
        content.BindingContext = page.BindingContext; page.Content = null; _pageContents[key] = content;
    }
    private void OnNavigationRequested(string page) => MainThread.BeginInvokeOnMainThread(() => ShowPage(page));
    private void OnTableDashboardClicked(object sender, EventArgs e) => ShowPage("Table Dashboard");
    private void OnDashboardClicked(object sender, EventArgs e) => ShowPage("Dashboard");
    private void OnPosClicked(object sender, EventArgs e) => ShowPage("POS");
    private void OnKitchenClicked(object sender, EventArgs e) => ShowPage("Kitchen");
    private void OnSettingsClicked(object sender, EventArgs e) => ShowPage("Settings");
    private void OnOrdersClicked(object sender, EventArgs e) => ShowPage("Orders");
    private void OnMenuManagementClicked(object sender, EventArgs e) => ShowPage("Menu Management");
    private void OnStaffManagementClicked(object sender, EventArgs e) => ShowPage("Staff Management");
    private void OnReportsClicked(object sender, EventArgs e) => ShowPage("Reports & Analytics");
    private void OnHelpClicked(object sender, EventArgs e) => ShowPage("Help & Support");
    private void OnMenuToggleClicked(object? sender, EventArgs e)
    {
        if (!MenuToggleButton.IsVisible) return;
        var open = !DrawerScrim.IsVisible;
        DrawerScrim.IsVisible = open;
        Sidebar.IsVisible = open;
    }
    private void OnWorkspaceSizeChanged(object? sender, EventArgs e)
    {
        var isCompact = Width > 0 && Width < 760;
        WorkspaceLayout.ColumnDefinitions[0].Width = isCompact ? new GridLength(0) : new GridLength(246);
        Grid.SetColumnSpan(Sidebar, isCompact ? 2 : 1);
        Sidebar.WidthRequest = 246;
        Sidebar.IsVisible = !isCompact || DrawerScrim.IsVisible;
        MenuToggleButton.IsVisible = isCompact;
        MenuToggleButton.Text = isCompact ? string.Empty : "Menu";
        DateLabel.Text = DateTime.Now.ToString(isCompact ? "d/M" : "dddd, d MMMM yyyy");
        DateIcon.IsVisible = !isCompact;
        ConnectionLabel.IsVisible = true;
        DateContainer.Padding = isCompact ? new Thickness(6, 7) : new Thickness(10, 8);
        PageTitleLabel.FontSize = isCompact ? 15 : 18;
        PageSubtitleLabel.IsVisible = !isCompact;
        if (!isCompact) DrawerScrim.IsVisible = false;
    }
    private async Task LoadProfileAsync()
    {
        try
        {
            var profile = await _authenticationService.GetProfileAsync();
            if (profile is null) return;
            ProfileNameLabel.Text = profile.DisplayName; ProfileEmailLabel.Text = profile.Email ?? "";
            ProfileButton.Text = profile.AvatarInitials;
        }
        catch (UnauthorizedAccessException) { await ((AppShell)Shell.Current).ShowLoginAsync(); }
    }
    private void OnProfileClicked(object sender, EventArgs e)
    {
        NotificationOverlay.IsVisible = false;
        ProfileOverlay.IsVisible = !ProfileOverlay.IsVisible;
    }
    private void OnProfileOverlayTapped(object? sender, TappedEventArgs e) => ProfileOverlay.IsVisible = false;
    private void OnNotificationsClicked(object sender, EventArgs e)
    {
        ProfileOverlay.IsVisible = false;
        NotificationOverlay.IsVisible = !NotificationOverlay.IsVisible;
    }
    private void OnNotificationOverlayTapped(object? sender, TappedEventArgs e) => NotificationOverlay.IsVisible = false;
    private void OnApiStatusChanged(object? sender, bool online) => UpdateConnectionBadge(online);
    private void UpdateConnectionBadge(bool online)
    {
        ConnectionLabel.Text = online ? "Online" : "Offline";
        var color = online ? Color.FromArgb("#16865B") : Color.FromArgb("#B93838");
        ConnectionLabel.TextColor = color;
        ConnectionDot.Fill = color;
        ConnectionBadge.BackgroundColor = online ? Color.FromArgb("#EAF8F0") : Color.FromArgb("#FDECEC");
    }
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        DrawerScrim.IsVisible = false; Sidebar.IsVisible = !MenuToggleButton.IsVisible;
        ProfileOverlay.IsVisible = false; NotificationOverlay.IsVisible = false; await _authenticationService.LogoutAsync();
        await ((AppShell)Shell.Current).ShowLoginAsync();
    }
    private void ShowPage(string page)
    {
        if (!_pageContents.TryGetValue(page, out var content)) return;
        PageHost.Content = content; PageTitleLabel.Text = PageTitles[page];
        if (MenuToggleButton.IsVisible)
        {
            DrawerScrim.IsVisible = false;
            Sidebar.IsVisible = false;
        }
        SetNavigationButtonState(TableDashboardButton, page == "Table Dashboard");
        SetNavigationButtonState(DashboardButton, page == "Dashboard"); SetNavigationButtonState(PosButton, page == "POS");
        SetNavigationButtonState(KitchenButton, page == "Kitchen"); SetNavigationButtonState(SettingsButton, page == "Settings");
        SetNavigationButtonState(OrdersButton, page == "Orders");
        SetNavigationButtonState(MenuManagementButton, page == "Menu Management");
        SetNavigationButtonState(StaffManagementButton, page == "Staff Management");
        SetNavigationButtonState(ReportsButton, page == "Reports & Analytics");
        SetNavigationButtonState(HelpButton, page == "Help & Support");
        if (page == "Dashboard") _ = _dashboardPage.RefreshDashboardAsync();
        else if (page == "Kitchen") _ = _kitchenPage.RefreshTicketsAsync();
        else if (page == "POS") _ = _posPage.RefreshOrdersAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (!_workspaceEventsAttached) return;
        _navigation.NavigationRequested -= OnNavigationRequested;
        _apiConnectivity.StatusChanged -= OnApiStatusChanged;
        _workspaceEventsAttached = false;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_workspaceEventsAttached) return;
        _navigation.NavigationRequested += OnNavigationRequested;
        _apiConnectivity.StatusChanged += OnApiStatusChanged;
        _workspaceEventsAttached = true;
        UpdateConnectionBadge(_apiConnectivity.IsOnline);
    }
    private static void SetNavigationButtonState(Button button, bool isSelected)
    {
        if (isSelected) button.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimarySoft");
        else { button.RemoveDynamicResource(VisualElement.BackgroundColorProperty); button.BackgroundColor = Colors.Transparent; }
        button.SetDynamicResource(Button.TextColorProperty, isSelected ? "PrimaryDark" : "TextPrimary");
        button.FontAttributes = isSelected ? FontAttributes.Bold : FontAttributes.None;
    }
}
