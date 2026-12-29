namespace RestaurantManagement.UI2.Services;

public sealed class WorkspaceNavigationService
{
    public event Action<string>? NavigationRequested;

    public void NavigateTo(string page) => NavigationRequested?.Invoke(page);
}