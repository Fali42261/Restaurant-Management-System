using Microsoft.Maui;
using Microsoft.Maui.Hosting;
namespace RestaurantManagement.UI2.WinUI;
public partial class App : MauiWinUIApplication
{
    public App() { InitializeComponent(); }
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}