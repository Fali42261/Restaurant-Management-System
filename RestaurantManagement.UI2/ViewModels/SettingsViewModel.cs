using System.Net.Mail;
using System.Windows.Input;
using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2.ViewModels;

public sealed class SettingsViewModel : BaseViewModel
{
    private readonly ISettingsService _service;
    private string _activeTab = "Profile Settings";
    private bool _isBusy;
    private string _statusMessage = "";

    public SettingsDocument Settings { get; private set; } = new();
    public string ActiveTab
    {
        get => _activeTab;
        private set
        {
            if (SetProperty(ref _activeTab, value))
                RefreshTabs();
        }
    }

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public bool IsProfileSettingsVisible => ActiveTab == "Profile Settings";
    public bool IsGeneralVisible => ActiveTab == "General Settings";
    public bool IsTaxesReceiptsVisible => ActiveTab == "Taxes & Receipts";
    public bool IsUsersRolesVisible => ActiveTab == "Users & Roles";
    public bool IsNotificationsVisible => ActiveTab == "Notifications";

    public ICommand ProfileSettingsTabCommand { get; }
    public ICommand GeneralSettingsTabCommand { get; }
    public ICommand TaxesReceiptsTabCommand { get; }
    public ICommand UsersRolesTabCommand { get; }
    public ICommand NotificationsTabCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand SaveCommand { get; }

    public SettingsViewModel(ISettingsService service)
    {
        _service = service;
        ProfileSettingsTabCommand = new RelayCommand(() => ActiveTab = "Profile Settings");
        GeneralSettingsTabCommand = new RelayCommand(() => ActiveTab = "General Settings");
        TaxesReceiptsTabCommand = new RelayCommand(() => ActiveTab = "Taxes & Receipts");
        UsersRolesTabCommand = new RelayCommand(() => ActiveTab = "Users & Roles");
        NotificationsTabCommand = new RelayCommand(() => ActiveTab = "Notifications");
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
    }

    private void RefreshTabs()
    {
        OnPropertyChanged(nameof(IsProfileSettingsVisible));
        OnPropertyChanged(nameof(IsGeneralVisible));
        OnPropertyChanged(nameof(IsTaxesReceiptsVisible));
        OnPropertyChanged(nameof(IsUsersRolesVisible));
        OnPropertyChanged(nameof(IsNotificationsVisible));
    }

    public Task LoadSettingsAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        IsBusy = true;
        StatusMessage = "";
        try
        {
            Settings = await _service.GetAsync();
            Settings.ProfileSettings ??= new ProfileSettings();
            Settings.General ??= new GeneralSettings();
            Settings.StoreProfile ??= new StoreProfileSettings();

            // Migrate existing profile values into the new Profile Settings section.
            var profile = Settings.ProfileSettings;
            var legacy = Settings.StoreProfile;
            if (string.IsNullOrWhiteSpace(profile.RestaurantName)) profile.RestaurantName = legacy.StoreName;
            if (string.IsNullOrWhiteSpace(profile.Email)) profile.Email = legacy.ContactEmail;
            if (string.IsNullOrWhiteSpace(profile.MobileNumber)) profile.MobileNumber = legacy.PhoneNumber;
            if (string.IsNullOrWhiteSpace(profile.Address)) profile.Address = legacy.Address;
            if (string.IsNullOrWhiteSpace(Settings.General.Currency)) Settings.General.Currency = legacy.Currency;
            if (string.IsNullOrWhiteSpace(Settings.General.Currency)) Settings.General.Currency = "INR";

            OnPropertyChanged(nameof(Settings));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Unable to load settings: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveAsync()
    {
        IsBusy = true;
        StatusMessage = "";
        try
        {
            var profile = Settings.ProfileSettings;
            if (string.IsNullOrWhiteSpace(profile.RestaurantName))
                throw new InvalidOperationException("Restaurant name is required.");

            if (!string.IsNullOrWhiteSpace(profile.Email) && !MailAddress.TryCreate(profile.Email, out _))
                throw new InvalidOperationException("Enter a valid email address.");

            if (!string.IsNullOrWhiteSpace(profile.Pincode) &&
                (profile.Pincode.Length != 6 || !profile.Pincode.All(char.IsDigit)))
                throw new InvalidOperationException("Pincode must contain exactly 6 digits.");

            if (!string.IsNullOrWhiteSpace(profile.Rating) &&
                (!decimal.TryParse(profile.Rating, out var rating) || rating < 0 || rating > 5))
                throw new InvalidOperationException("Rating must be between 0 and 5.");

            if (!string.IsNullOrWhiteSpace(profile.GstNumber) &&
                (profile.GstNumber.Length != 15 || !profile.GstNumber.All(char.IsLetterOrDigit)))
                throw new InvalidOperationException("GST number must contain 15 letters or digits.");

            if (!decimal.TryParse(Settings.TaxesReceipts.GstRate, out var rate) || rate < 0 || rate > 100)
                throw new InvalidOperationException("GST rate must be between 0 and 100.");

            // Keep the legacy API fields in sync until the API contract is updated separately.
            Settings.StoreProfile.StoreName = profile.RestaurantName;
            Settings.StoreProfile.ContactEmail = profile.Email;
            Settings.StoreProfile.PhoneNumber = profile.MobileNumber;
            Settings.StoreProfile.Address = profile.Address;
            Settings.StoreProfile.Currency = Settings.General.Currency;

            await _service.SaveAsync(Settings);
            StatusMessage = "Settings saved successfully.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
