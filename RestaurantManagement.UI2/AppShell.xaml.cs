namespace RestaurantManagement.UI2;

public partial class AppShell : Shell
{
    public AppShell() => InitializeComponent();

    public async Task ShowWorkspaceAsync()
    {
        FlyoutBehavior = Microsoft.Maui.Controls.FlyoutBehavior.Flyout;
        await GoToAsync("//dashboard");
    }

    public async Task ShowLoginAsync()
    {
        FlyoutBehavior = Microsoft.Maui.Controls.FlyoutBehavior.Disabled;
        await GoToAsync("//login");
    }
}
