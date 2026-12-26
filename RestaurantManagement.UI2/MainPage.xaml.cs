using RestaurantManagement.UI2.ViewModels;

namespace RestaurantManagement.UI2;

public partial class MainPage : ContentPage
{
    public MainPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
