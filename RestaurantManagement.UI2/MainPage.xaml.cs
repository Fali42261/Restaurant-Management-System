namespace RestaurantManagement.UI2;

public partial class MainPage : ContentPage
{
    public MainPage(ViewModels.DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}