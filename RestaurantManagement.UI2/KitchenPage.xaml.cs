using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class KitchenPage : ContentPage
{
    private readonly IPosOrderService _orders;
    public KitchenPage(IPosOrderService orders)
    {
        InitializeComponent();
        _orders = orders;
        _ = RefreshAsync();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = RefreshAsync();
    }

    private async void OnAdvanceClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: PosKotTicket ticket }) return;
        var next = ticket.Status switch
        {
            "Pending" => "Preparing",
            "Preparing" => "Ready",
            "Ready" => "Served",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(next)) return;
        try
        {
            await _orders.UpdateKotStatusAsync(ticket.Id, next);
            await RefreshAsync();
        }
        catch (Exception ex) { await DisplayAlert("Kitchen ticket", ex.Message, "OK"); }
    }

    private async Task RefreshAsync()
    {
        var tickets = await _orders.GetKitchenTicketsAsync();
        TicketsList.ItemsSource = tickets;
    }
}
