using RestaurantManagement.UI2.ViewModels;

namespace RestaurantManagement.UI2;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is LoginViewModel vm)
        {
            vm.Password = string.Empty;
            vm.IsPasswordVisible = false;
            vm.ErrorMessage = string.Empty;
        }
    }
}