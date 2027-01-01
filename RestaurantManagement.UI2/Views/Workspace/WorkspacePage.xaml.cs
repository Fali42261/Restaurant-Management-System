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
    private readonly Dictionary<string, View> _pageContents = new();
    private static readonly IReadOnlyDictionary<string, string> PageTitles = new Dictionary<string, string>
    {
        ["Dashboard"] = "Dashboard", ["Table Dashboard"] = "Table Dashboard",
        ["POS"] = "POS", ["Kitchen"] = "Kitchen", ["Settings"] = "Settings"
    };
    public WorkspacePage(IServiceProvider services, WorkspaceNavigationService navigation, IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _navigation = navigation; _authenticationService = authenticationService;
        _dashboardPage = services.GetRequiredService<MainPage>();
        _posPage = services.GetRequiredService<PosPage>();
        _kitchenPage = services.GetRequiredService<KitchenPage>();
        _settingsPage = services.GetRequiredService<SettingsPage>();
        CapturePageContent("Dashboard", _dashboardPage); CapturePageContent("POS", _posPage);
        _pageContents["Table Dashboard"] = _pageContents["Dashboard"];
        CapturePageContent("Kitchen", _kitchenPage); CapturePageContent("Settings", _settingsPage);
        _navigation.NavigationRequested += OnNavigationRequested;
        DateLabel.Text = DateTime.Now.ToString("ddd, dd MMM yyyy");
        _ = LoadProfileAsync(); ShowPage("Dashboard");
    }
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
        DateContainer.IsVisible = !isCompact;
        if (!isCompact) DrawerScrim.IsVisible = false;
    }
    private async Task LoadProfileAsync()
    {
        try
        {
            var profile = await _authenticationService.GetProfileAsync();
            if (profile is null) return;
            ProfileNameLabel.Text = profile.FullName ?? ""; ProfileEmailLabel.Text = profile.Email ?? "";
            ProfileButton.Text = profile.AvatarInitials; SidebarInitialsLabel.Text = profile.AvatarInitials;
            SidebarNameLabel.Text = profile.FullName ?? "";
        }
        catch (UnauthorizedAccessException) { await ((AppShell)Shell.Current).ShowLoginAsync(); }
    }
    private void OnProfileClicked(object sender, EventArgs e) => ProfileOverlay.IsVisible = !ProfileOverlay.IsVisible;
    private void OnProfileOverlayTapped(object? sender, TappedEventArgs e) => ProfileOverlay.IsVisible = false;
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        DrawerScrim.IsVisible = false; Sidebar.IsVisible = !MenuToggleButton.IsVisible;
        ProfileOverlay.IsVisible = false; await _authenticationService.LogoutAsync();
        await ((AppShell)Shell.Current).ShowLoginAsync();
    }
    private void OnUnavailableMenuClicked(object sender, EventArgs e) { }
    private void ShowPage(string page)
    {
        if (!_pageContents.TryGetValue(page, out var content)) { page = "Dashboard"; content = _pageContents["Dashboard"]; }
        PageHost.Content = content; PageTitleLabel.Text = PageTitles[page];
        if (MenuToggleButton.IsVisible)
        {
            DrawerScrim.IsVisible = false;
            Sidebar.IsVisible = false;
        }
        SetNavigationButtonState(TableDashboardButton, page == "Table Dashboard");
        SetNavigationButtonState(DashboardButton, page == "Dashboard"); SetNavigationButtonState(PosButton, page == "POS");
        SetNavigationButtonState(KitchenButton, page == "Kitchen"); SetNavigationButtonState(SettingsButton, page == "Settings");
        if (page == "Dashboard") _ = _dashboardPage.RefreshDashboardAsync();
        else if (page == "Kitchen") _ = _kitchenPage.RefreshTicketsAsync();
        else if (page == "POS") _ = _posPage.RefreshOrdersAsync();
    }
    private static void SetNavigationButtonState(Button button, bool isSelected)
    {
        if (isSelected) button.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimarySoft");
        else { button.RemoveDynamicResource(VisualElement.BackgroundColorProperty); button.BackgroundColor = Colors.Transparent; }
        button.SetDynamicResource(Button.TextColorProperty, isSelected ? "PrimaryDark" : "TextPrimary");
        button.FontAttributes = isSelected ? FontAttributes.Bold : FontAttributes.None;
    }
}
