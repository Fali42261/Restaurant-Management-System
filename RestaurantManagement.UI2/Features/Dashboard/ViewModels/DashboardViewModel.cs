using System.Collections.ObjectModel;
using RestaurantManagement.UI2.Core;
using RestaurantManagement.UI2.Features.Modules;
namespace RestaurantManagement.UI2.Features.Dashboard.ViewModels;
public sealed class DashboardViewModel : ObservableObject
{
    private string _pageTitle = "Business Dashboard";
    private string _pageSubtitle = "A clear view of your restaurant operations.";
    private ModuleItem? _selectedModule;
    public DashboardViewModel()
    {
        Modules = new ObservableCollection<ModuleItem>(ModuleCatalog.All);
        NavigateCommand = new RelayCommand(parameter =>
        {
            if (parameter is ModuleItem module) SelectedModule = module;
        });
        BackToDashboardCommand = new RelayCommand(() => SelectedModule = null);
    }
    public ObservableCollection<ModuleItem> Modules { get; }
    public RelayCommand NavigateCommand { get; }
    public RelayCommand BackToDashboardCommand { get; }
    public string PageTitle { get => _pageTitle; private set => SetProperty(ref _pageTitle, value); }
    public string PageSubtitle { get => _pageSubtitle; private set => SetProperty(ref _pageSubtitle, value); }
    public ModuleItem? SelectedModule
    {
        get => _selectedModule;
        private set
        {
            if (!SetProperty(ref _selectedModule, value)) return;
            PageTitle = value?.Name ?? "Business Dashboard";
            PageSubtitle = value?.Description ?? "A clear view of your restaurant operations.";
            OnPropertyChanged(nameof(IsDashboardVisible));
            OnPropertyChanged(nameof(IsModuleVisible));
        }
    }
    public bool IsDashboardVisible => SelectedModule is null;
    public bool IsModuleVisible => SelectedModule is not null;
}