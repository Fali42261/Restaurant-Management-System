namespace RestaurantManagement.UI2;

public partial class AppShell : Shell
{
    public AppShell() => InitializeComponent();

    public async Task ShowWorkspaceAsync()
    {
        FlyoutBehavior = FlyoutBehavior.Flyout;
        await GoToAsync("//dashboard");
    }

    public async Task ShowLoginAsync()
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;
        await GoToAsync("//login");
    }
}
