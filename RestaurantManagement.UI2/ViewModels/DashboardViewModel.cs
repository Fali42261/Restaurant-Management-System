using System.Collections.ObjectModel;
using System.Windows.Input;
using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2.ViewModels;

public sealed class DashboardViewModel : BaseViewModel
{
    private readonly IDashboardService _dashboardService;
    private readonly IAuthenticationService _authenticationService;
    private string _lastUpdated = "Not loaded";
    private string _pageTitle = "Overview";
    private string _errorMessage = string.Empty;
    private string _ownerName = "Owner";
    private string _ownerEmail = string.Empty;
    private string _ownerMobile = string.Empty;
    private string _ownerInitials = "O";
    private ImageSource? _profileImage;
    private bool _isBusy;
    public string CurrentDateLabel => DateTime.Now.ToString("dd MMM yyyy");

    public DashboardViewModel(IDashboardService dashboardService, IAuthenticationService authenticationService)
    {
        _dashboardService = dashboardService;
        _authenticationService = authenticationService;
        RefreshCommand = new RelayCommand(() => _ = LoadDashboardAsync());
        _ = LoadDashboardAsync();
        _ = LoadProfileAsync();
    }

    public ObservableCollection<DashboardStat> Stats { get; } = [];
    public ObservableCollection<RecentOrder> RecentOrders { get; } = [];
    public ObservableCollection<RevenueDay> WeeklyRevenue { get; } = [];
    public ICommand RefreshCommand { get; }
    public string LastUpdated { get => _lastUpdated; private set => SetProperty(ref _lastUpdated, value); }
    public string PageTitle { get => _pageTitle; set => SetProperty(ref _pageTitle, value); }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public string OwnerName { get => _ownerName; private set => SetProperty(ref _ownerName, value); }
    public string OwnerEmail { get => _ownerEmail; private set => SetProperty(ref _ownerEmail, value); }
    public string OwnerMobile { get => _ownerMobile; private set => SetProperty(ref _ownerMobile, value); }
    public string OwnerInitials { get => _ownerInitials; private set => SetProperty(ref _ownerInitials, value); }
    public ImageSource? ProfileImage { get => _profileImage; private set { if (SetProperty(ref _profileImage, value)) { OnPropertyChanged(nameof(HasProfileImage)); OnPropertyChanged(nameof(ShowInitials)); } } }
    public bool HasProfileImage => ProfileImage is not null;
    public bool ShowInitials => !HasProfileImage;

    public Task ReloadProfileAsync() => LoadProfileAsync();

    private async Task LoadProfileAsync()
    {
        try
        {
            var profile = await _authenticationService.GetProfileAsync();
            if (profile is null) return;
            OwnerName = profile.FullName;
            OwnerEmail = profile.Email;
            OwnerMobile = profile.MobileNumber;
            OwnerInitials = string.IsNullOrWhiteSpace(profile.Initials) ? "O" : profile.Initials;
            if (!string.IsNullOrWhiteSpace(profile.ProfileImageBase64))
            {
                var bytes = Convert.FromBase64String(profile.ProfileImageBase64);
                ProfileImage = ImageSource.FromStream(() => new MemoryStream(bytes));
            }
        }
        catch { /* Profile remains available through the signed-in session even if refresh is offline. */ }
    }

    private async Task LoadDashboardAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var data = await _dashboardService.GetDashboardAsync();
            Stats.Clear(); RecentOrders.Clear(); WeeklyRevenue.Clear();
            foreach (var item in data.Stats) Stats.Add(item);
            foreach (var item in data.RecentOrders) RecentOrders.Add(item);
            foreach (var item in data.WeeklyRevenue) WeeklyRevenue.Add(item);
            LastUpdated = $"API updated at {data.GeneratedAtUtc.ToLocalTime():hh:mm tt}";
        }
        catch (Exception ex) { ErrorMessage = ex.Message; LastUpdated = "Dashboard unavailable"; }
        finally { IsBusy = false; }
    }
}
