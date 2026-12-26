using RestaurantManagement.UI2.Features.Dashboard.Views;
namespace RestaurantManagement.UI2;
public partial class App : Application
{
    public App(DashboardPage dashboardPage)
    {
        InitializeComponent();
        MainPage = dashboardPage;
    }
}