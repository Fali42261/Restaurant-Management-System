using System.Windows.Input;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2.ViewModels;

public sealed class LoginViewModel : BaseViewModel
{
    private readonly IAuthenticationService _authentication;
    private readonly IOutboxSyncService _outbox;
    private string _identifier = string.Empty;
    private string _password = string.Empty;
    private string _errorMessage = string.Empty;
    private bool _isPasswordVisible;
    private bool _isBusy;

    public LoginViewModel(IAuthenticationService authentication, IOutboxSyncService outbox)
    {
        _authentication = authentication;
        _outbox = outbox;
        SignInCommand = new AsyncRelayCommand(SignInAsync, () => !IsBusy);
        CreateAccountCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("register-owner"));
        ChangePasswordCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("change-password"));
        TogglePasswordCommand = new RelayCommand(() => IsPasswordVisible = !IsPasswordVisible);
    }

    public string Identifier { get => _identifier; set => SetProperty(ref _identifier, value); }
    public string Password { get => _password; set => SetProperty(ref _password, value); }
    public string ErrorMessage { get => _errorMessage; set { if (SetProperty(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError)); } }
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsNotBusy => !IsBusy;
    public bool IsPasswordVisible
    {
        get => _isPasswordVisible;
        set
        {
            if (!SetProperty(ref _isPasswordVisible, value)) return;
            OnPropertyChanged(nameof(IsPasswordHidden));
            OnPropertyChanged(nameof(PasswordIcon));
        }
    }
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
                (SignInCommand as AsyncRelayCommand)?.NotifyCanExecuteChanged();
        }
    }

    public bool IsPasswordHidden => !IsPasswordVisible;
    public string PasswordIcon => IsPasswordVisible ? "eye.png" : "eye_off.png";
    public ICommand SignInCommand { get; }
    public ICommand CreateAccountCommand { get; }
    public ICommand ChangePasswordCommand { get; }
    public ICommand TogglePasswordCommand { get; }

    private async Task SignInAsync()
    {
        ErrorMessage = string.Empty;
        if (string.IsNullOrWhiteSpace(Identifier) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Enter both email/mobile and password.";
            return;
        }

        IsBusy = true;
        try
        {
            if (!await _authentication.LoginAsync(Identifier.Trim(), Password))
            {
                ErrorMessage = "Sign-in failed. Check your credentials or account details.";
                return;
            }

            await _outbox.SyncPendingAsync();
            await ((AppShell)Shell.Current).ShowWorkspaceAsync();
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
