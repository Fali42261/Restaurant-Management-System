using System.Windows.Input;
using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Services;
namespace RestaurantManagement.UI2.ViewModels;
public sealed class SettingsViewModel : BaseViewModel
{
    private readonly ISettingsService _service;
    private string _activeTab = "Store Profile";
    private bool _isBusy;
    private string _statusMessage = "";
    public SettingsDocument Settings { get; private set; } = new();
    public string ActiveTab { get => _activeTab; private set { if (SetProperty(ref _activeTab, value)) RefreshTabs(); } }
    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public bool IsGeneralVisible => ActiveTab == "General";
    public bool IsStoreProfileVisible => ActiveTab == "Store Profile";
    public bool IsPaymentMethodsVisible => ActiveTab == "Payment Methods";
    public bool IsTaxesReceiptsVisible => ActiveTab == "Taxes & Receipts";
    public bool IsUsersRolesVisible => ActiveTab == "Users & Roles";
    public bool IsNotificationsVisible => ActiveTab == "Notifications";
    public ICommand GeneralTabCommand { get; }
    public ICommand StoreProfileTabCommand { get; }
    public ICommand PaymentMethodsTabCommand { get; }
    public ICommand TaxesReceiptsTabCommand { get; }
    public ICommand UsersRolesTabCommand { get; }
    public ICommand NotificationsTabCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand SaveCommand { get; }
    public SettingsViewModel(ISettingsService service)
    {
        _service = service;
        GeneralTabCommand = new RelayCommand(() => ActiveTab = "General");
        StoreProfileTabCommand = new RelayCommand(() => ActiveTab = "Store Profile");
        PaymentMethodsTabCommand = new RelayCommand(() => ActiveTab = "Payment Methods");
        TaxesReceiptsTabCommand = new RelayCommand(() => ActiveTab = "Taxes & Receipts");
        UsersRolesTabCommand = new RelayCommand(() => ActiveTab = "Users & Roles");
        NotificationsTabCommand = new RelayCommand(() => ActiveTab = "Notifications");
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
    }
    private void RefreshTabs()
    {
        OnPropertyChanged(nameof(IsGeneralVisible)); OnPropertyChanged(nameof(IsStoreProfileVisible));
        OnPropertyChanged(nameof(IsPaymentMethodsVisible)); OnPropertyChanged(nameof(IsTaxesReceiptsVisible));
        OnPropertyChanged(nameof(IsUsersRolesVisible)); OnPropertyChanged(nameof(IsNotificationsVisible));
    }
    private async Task LoadAsync()
    {
        IsBusy = true; StatusMessage = "";
        try { Settings = await _service.GetAsync(); OnPropertyChanged(nameof(Settings)); }
        catch (Exception ex) { StatusMessage = ex.Message; }
        finally { IsBusy = false; }
    }
    private async Task SaveAsync()
    {
        IsBusy = true; StatusMessage = "";
        try
        {
            if (string.IsNullOrWhiteSpace(Settings.StoreProfile.StoreName) && IsStoreProfileVisible)
                throw new InvalidOperationException("Restaurant name is required.");
            if (!decimal.TryParse(Settings.TaxesReceipts.GstRate, out var rate) || rate < 0 || rate > 100)
                throw new InvalidOperationException("GST rate must be between 0 and 100.");
            await _service.SaveAsync(Settings);
            StatusMessage = "Settings saved successfully.";
        }
        catch (Exception ex) { StatusMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
