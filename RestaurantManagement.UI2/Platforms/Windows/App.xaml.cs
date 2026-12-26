using Microsoft.UI.Xaml;

namespace RestaurantManagement.UI2.WinUI;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        StartupDiagnostics.Register();
        UnhandledException += (_, args) =>
            StartupDiagnostics.Write("WinUI.UnhandledException", args.Exception);

        try
        {
            InitializeComponent();
        }
        catch (Exception exception)
        {
            StartupDiagnostics.Write("WinUI.InitializeComponent", exception);
            throw;
        }
    }

    protected override MauiApp CreateMauiApp()
    {
        try
        {
            return MauiProgram.CreateMauiApp();
        }
        catch (Exception exception)
        {
            StartupDiagnostics.Write("MauiProgram.CreateMauiApp", exception);
            throw;
        }
    }
}
