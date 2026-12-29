using RestaurantManagement.UI2.ViewModels;

namespace RestaurantManagement.UI2;

public partial class KitchenPage : ContentPage
{
    private readonly KitchenViewModel _viewModel;

    public KitchenPage(KitchenViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    public Task RefreshTicketsAsync() => _viewModel.OnAppearingAsync();

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = _viewModel.OnAppearingAsync();
    }
}