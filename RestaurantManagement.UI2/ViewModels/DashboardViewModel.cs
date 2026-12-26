using System.Collections.ObjectModel;
using System.Windows.Input;
using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2.ViewModels;

public sealed class DashboardViewModel : BaseViewModel
{
    private readonly IDashboardService _dashboardService;
    private string _lastUpdated = "Updated just now";
    private string _pageTitle = "Overview";

    public DashboardViewModel(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
        RefreshCommand = new RelayCommand(LoadDashboard);
        LoadDashboard();
    }

    public ObservableCollection<DashboardStat> Stats { get; } = [];
    public ObservableCollection<RecentOrder> RecentOrders { get; } = [];
    public ObservableCollection<RevenueDay> WeeklyRevenue { get; } = [];

    public ICommand RefreshCommand { get; }

    public string LastUpdated
    {
        get => _lastUpdated;
        private set => SetProperty(ref _lastUpdated, value);
    }

    public string PageTitle
    {
        get => _pageTitle;
        set => SetProperty(ref _pageTitle, value);
    }

    private void LoadDashboard()
    {
        Stats.Clear();
        RecentOrders.Clear();
        WeeklyRevenue.Clear();

        foreach (var item in _dashboardService.GetStats())
            Stats.Add(item);

        foreach (var item in _dashboardService.GetRecentOrders())
            RecentOrders.Add(item);

        foreach (var item in _dashboardService.GetWeeklyRevenue())
            WeeklyRevenue.Add(item);

        LastUpdated = $"Updated at {DateTime.Now:hh:mm tt}";
    }
}