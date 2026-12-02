using System.Net.Http;
using System.Windows.Input;
using Microsoft.Maui.Storage;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.Models.Responses;
using RestaurantManagement.UI.Services;
using RestaurantManagement.UI.Services.Interfaces;
using RestaurantManagement.UI.Views;
using RestaurantManagement.UI.Validation;

namespace RestaurantManagement.UI.ViewModels;

public sealed class LoginViewModel : BaseViewModel
{
    private readonly IAuthService _authService;
    private string _emailOrMobile = string.Empty;
    private string _password = string.Empty;
    private bool _canSignIn = true;

    public LoginViewModel(IAuthService authService)
    {
        _authService = authService;
        Title = "Sign in";
        SignInCommand = new Command(async () => await SignInAsync());
        GoToRegisterCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(RegisterPage)));
        GoToResetPasswordCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(ResetPasswordPage)));
        GoToChangePasswordCommand = new Command(async () =>
        {
            var accessToken = await SecureStorage.Default.GetAsync(Configuration.AppConfig.Security.AccessTokenStorageKey);
            var targetPage = string.IsNullOrWhiteSpace(accessToken) ? nameof(ResetPasswordPage) : nameof(ChangePasswordPage);
            await Shell.Current.GoToAsync(targetPage);
        });
    }

    public string EmailOrMobile { get => _emailOrMobile; set => SetProperty(ref _emailOrMobile, value); }
    public string Password { get => _password; set => SetProperty(ref _password, value); }
    public bool CanSignIn
    {
        get => _canSignIn;
        private set => SetProperty(ref _canSignIn, value);
    }

    public ICommand SignInCommand { get; }
    public ICommand GoToRegisterCommand { get; }
    public ICommand GoToResetPasswordCommand { get; }
    public ICommand GoToChangePasswordCommand { get; }

    private async Task SignInAsync()
    {
        if (IsBusy || !CanSignIn) return;
        var validationMessage = AuthRequestValidator.ValidateLogin(EmailOrMobile, Password);
        if (validationMessage is not null) { ToastService.Error(validationMessage); return; }

        try
        {
            CanSignIn = false;
            IsBusy = true;
            var request = new LoginRequest(EmailOrMobile.Trim(), Password);
            var user = await _authService.SignInAsync(request);
            var restaurants = RestaurantSession.Restaurants;
            var selected = restaurants.FirstOrDefault();

            if (user.Id <= 0 || selected is null || selected.RestaurantId <= 0 ||
                string.IsNullOrWhiteSpace(selected.Name))
            {
                RestaurantSession.Clear();
                ToastService.Error("Login response is incomplete: no active restaurant was returned. Dashboard was not opened.");
                return;
            }

            // Dashboard opens only after the API returned valid tokens, user details,
            // and an active restaurant in the same successful login response.
            RestaurantSession.Set(user, restaurants, selected);
            await Shell.Current.GoToAsync(nameof(DashboardPage));
        }
        catch (ApiException ex)
        {
            ToastService.Error(ex.Message);
        }
        catch (HttpRequestException)
        {
            ToastService.Error($"Cannot reach the API at {Configuration.AppConfig.Api.BaseUrl}. Start the API and check the configured base URL.");
        }
        catch (TaskCanceledException)
        {
            ToastService.Error("The API did not respond in time. Please try again.");
        }
        catch (Exception ex)
        {
            ToastService.Error($"Sign in failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
            CanSignIn = true;
        }
    }
}
