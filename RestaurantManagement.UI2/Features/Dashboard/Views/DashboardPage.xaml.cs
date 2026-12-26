using RestaurantManagement.UI2.Features.Dashboard.ViewModels;
namespace RestaurantManagement.UI2.Features.Dashboard.Views;
public partial class DashboardPage : ContentPage
{
    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}