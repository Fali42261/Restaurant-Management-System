using Microsoft.UI.Xaml;
namespace RestaurantManagement.UI2.WinUI;
public partial class App : MauiWinUIApplication
{
    public App() { InitializeComponent(); }
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}