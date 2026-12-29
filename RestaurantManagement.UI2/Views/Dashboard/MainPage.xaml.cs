using RestaurantManagement.UI2.ViewModels;

namespace RestaurantManagement.UI2;

public partial class MainPage : ContentPage
{
    private readonly DashboardViewModel _viewModel;

    public MainPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    public async Task RefreshDashboardAsync()
    {
        await _viewModel.ReloadProfileAsync();
        await _viewModel.RefreshDashboardAsync();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = _viewModel.ReloadProfileAsync();
    }
}