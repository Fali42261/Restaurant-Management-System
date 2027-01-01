using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class ApiLoadingOverlay : ContentView
{
    public ApiLoadingOverlay(ApiLoadingService loadingService)
    {
        InitializeComponent();
        BindingContext = loadingService;
    }
}
