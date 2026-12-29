using Microsoft.Extensions.DependencyInjection;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class WorkspacePage : ContentPage
{
    private readonly MainPage _dashboardPage;
    private readonly PosPage _posPage;
    private readonly KitchenPage _kitchenPage;
    private readonly ThemeSettingsPage _settingsPage;
    private readonly WorkspaceNavigationService _navigation;
    private readonly Dictionary<string, View> _pageContents = new();

    private static readonly IReadOnlyDictionary<string, string> PageTitles =
        new Dictionary<string, string>
        {
            ["Dashboard"] = "Dashboard",
            ["POS"] = "POS Billing",
            ["Kitchen"] = "Kitchen / KOT",
            ["Settings"] = "Settings"
        };

    public WorkspacePage(IServiceProvider services, WorkspaceNavigationService navigation)
    {
        InitializeComponent();
        _navigation = navigation;
        _dashboardPage = services.GetRequiredService<MainPage>();
        _posPage = services.GetRequiredService<PosPage>();
        _kitchenPage = services.GetRequiredService<KitchenPage>();
        _settingsPage = services.GetRequiredService<ThemeSettingsPage>();

        CapturePageContent("Dashboard", _dashboardPage);
        CapturePageContent("POS", _posPage);
        CapturePageContent("Kitchen", _kitchenPage);
        CapturePageContent("Settings", _settingsPage);

        _navigation.NavigationRequested += OnNavigationRequested;
        DateLabel.Text = DateTime.Now.ToString("ddd, dd MMM yyyy");
        ShowPage("Dashboard");
    }

    private void CapturePageContent(string key, ContentPage page)
    {
        var content = page.Content
            ?? throw new InvalidOperationException($"{key} page has no content.");

        // The page's root view is hosted inside WorkspacePage rather than inside
        // its original ContentPage. Preserve the original page BindingContext;
        // otherwise all compiled/runtime bindings resolve against WorkspacePage.
        content.BindingContext = page.BindingContext;

        page.Content = null;
        _pageContents[key] = content;
    }

    private void OnNavigationRequested(string page) =>
        MainThread.BeginInvokeOnMainThread(() => ShowPage(page));

    private void OnDashboardClicked(object sender, EventArgs e) => ShowPage("Dashboard");
    private void OnPosClicked(object sender, EventArgs e) => ShowPage("POS");
    private void OnKitchenClicked(object sender, EventArgs e) => ShowPage("Kitchen");
    private void OnSettingsClicked(object sender, EventArgs e) => ShowPage("Settings");

    private void ShowPage(string page)
    {
        if (!_pageContents.TryGetValue(page, out var content))
        {
            page = "Dashboard";
            content = _pageContents["Dashboard"];
        }

        PageHost.Content = content;
        PageTitleLabel.Text = PageTitles[page];

        SetNavigationButtonState(DashboardButton, page == "Dashboard");
        SetNavigationButtonState(PosButton, page == "POS");
        SetNavigationButtonState(KitchenButton, page == "Kitchen");
        SetNavigationButtonState(SettingsButton, page == "Settings");

        if (page == "Dashboard")
            _ = _dashboardPage.RefreshDashboardAsync();
        else if (page == "Kitchen")
            _ = _kitchenPage.RefreshTicketsAsync();
        else if (page == "POS")
            _ = _posPage.RefreshOrdersAsync();
    }

    private static void SetNavigationButtonState(Button button, bool isSelected)
    {
        button.BackgroundColor = isSelected ? Color.FromArgb("#EAF4F5") : Colors.Transparent;
        button.TextColor = isSelected
            ? Color.FromArgb("#075B66")
            : (Color)Application.Current!.Resources["TextPrimary"];
        button.FontAttributes = isSelected ? FontAttributes.Bold : FontAttributes.None;
    }
}