using RestaurantManagement.UI2.ViewModels;
namespace RestaurantManagement.UI2;
public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.LoadCommand.CanExecute(null)) _viewModel.LoadCommand.Execute(null);
    }
}
